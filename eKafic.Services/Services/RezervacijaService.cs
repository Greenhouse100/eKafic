using System.Data;
using System.Linq.Expressions;
using System.Security.Cryptography;
using eKafic.Model.Constants;
using eKafic.Model.Enums;
using eKafic.Model.Exceptions;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using eKafic.Services.StateMachine;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace eKafic.Services.Services;

public class RezervacijaService : IRezervacijaService
{
    private readonly EKaficContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<RezervacijaService> _logger;

    public RezervacijaService(EKaficContext db, ICurrentUserService currentUser, IMessagePublisher publisher, ILogger<RezervacijaService> logger)
    {
        _db = db;
        _currentUser = currentUser;
        _publisher = publisher;
        _logger = logger;
    }

    internal static readonly Expression<Func<Rezervacija, RezervacijaResponse>> Projekcija = r => new RezervacijaResponse
    {
        Id = r.Id,
        Sifra = r.Sifra,
        KorisnikId = r.KorisnikId,
        KorisnikImePrezime = r.Korisnik.Ime + " " + r.Korisnik.Prezime,
        KorisnikEmail = r.Korisnik.Email,
        KaficId = r.Sto.KaficId,
        KaficNaziv = r.Sto.Kafic.Naziv,
        KaficImaSliku = r.Sto.Kafic.Slika != null,
        StoId = r.StoId,
        StoOznaka = r.Sto.Oznaka,
        ZonaNaziv = r.Sto.Zona.Naziv,
        BrojMjestaStola = r.Sto.BrojMjesta,
        Pocetak = r.Pocetak,
        Kraj = r.Kraj,
        BrojOsoba = r.BrojOsoba,
        Napomena = r.Napomena,
        Status = r.Status,
        DatumKreiranja = r.DatumKreiranja,
        RazlogOdbijanja = r.RazlogOdbijanja,
        RazlogOtkazivanja = r.RazlogOtkazivanja != null ? r.RazlogOtkazivanja.Naziv : null,
        ImaRecenziju = r.Recenzija != null
    };

    public async Task<RezervacijeStranicaResponse> GetPagedAsync(RezervacijaSearchObject search, CancellationToken ct = default)
    {
        var query = _db.Rezervacije.AsNoTracking().AsQueryable();

        if (search.KaficId.HasValue)
        {
            query = query.Where(r => r.Sto.KaficId == search.KaficId);
        }

        if (search.Status.HasValue)
        {
            query = query.Where(r => r.Status == search.Status);
        }

        if (search.DatumOd.HasValue)
        {
            var od = Vrijeme.PocetakDanaUtc(search.DatumOd.Value);
            query = query.Where(r => r.Pocetak >= od);
        }

        if (search.DatumDo.HasValue)
        {
            var doDatuma = Vrijeme.PocetakDanaUtc(search.DatumDo.Value.AddDays(1));
            query = query.Where(r => r.Pocetak < doDatuma);
        }

        if (!string.IsNullOrWhiteSpace(search.Tekst))
        {
            var tekst = search.Tekst.Trim();
            query = query.Where(r => (r.Korisnik.Ime + " " + r.Korisnik.Prezime).Contains(tekst)
                || r.Korisnik.Email.Contains(tekst) || r.Sifra.Contains(tekst));
        }

        var stranica = await query.OrderByDescending(r => r.DatumKreiranja).Select(Projekcija).ToPagedResultAsync(search, ct);

        // Vlasniku je ključno koliko gostiju dolazi: zbir gostiju svih rezervacija koje odgovaraju filteru (ne samo stranice).
        return new RezervacijeStranicaResponse
        {
            Items = stranica.Items,
            TotalCount = stranica.TotalCount,
            Page = stranica.Page,
            PageSize = stranica.PageSize,
            UkupnoGostiju = await query.SumAsync(r => r.BrojOsoba, ct)
        };
    }

    public Task<PagedResult<RezervacijaResponse>> GetMojeAsync(MojeRezervacijeSearchObject search, CancellationToken ct = default)
    {
        var sada = Vrijeme.UtcSada;
        var korisnikId = _currentUser.KorisnikId;
        var query = _db.Rezervacije.AsNoTracking().Where(r => r.KorisnikId == korisnikId);

        // Predstojeće: najnovije poslana rezervacija je na vrhu (korisnik se nakon slanja zahtjeva vraća na ovu listu).
        // Historija: najskorija posjeta je na vrhu.
        query = search.Predstojece
            ? query.Where(r => RezervacijaStateMachine.AktivniStatusi.Contains(r.Status) && r.Kraj > sada)
                .OrderByDescending(r => r.DatumKreiranja).ThenByDescending(r => r.Id)
            : query.Where(r => !(RezervacijaStateMachine.AktivniStatusi.Contains(r.Status) && r.Kraj > sada))
                .OrderByDescending(r => r.Pocetak);

        return query.Select(Projekcija).ToPagedResultAsync(search, ct);
    }

    public async Task<RezervacijaDetailResponse> GetDetailAsync(int id, CancellationToken ct = default)
    {
        var osnovno = await _db.Rezervacije.AsNoTracking().Where(r => r.Id == id).Select(Projekcija).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Rezervacija nije pronađena.");

        var isVlasnik = osnovno.KorisnikId == _currentUser.KorisnikId;
        if (!isVlasnik && !_currentUser.IsAdmin)
        {
            throw new ForbiddenException("Nemate pravo pristupa ovoj rezervaciji.");
        }

        var historija = await _db.RezervacijeHistorija.AsNoTracking().Where(h => h.RezervacijaId == id)
            .OrderByDescending(h => h.Datum).ThenByDescending(h => h.Id)
            .Select(h => new RezervacijaHistorijaResponse
            {
                StariStatus = h.StariStatus,
                NoviStatus = h.NoviStatus,
                Datum = h.Datum,
                IzvrsioImePrezime = h.IzvrsioKorisnik != null ? h.IzvrsioKorisnik.Ime + " " + h.IzvrsioKorisnik.Prezime : "Sistem",
                IzvrsioUloga = h.IzvrsioKorisnik == null ? "Sistem"
                    : h.IzvrsioKorisnik.Uloge.Any(u => u.Uloga.Naziv == Roles.Admin) ? "Administrator" : "Korisnik",
                Napomena = h.Napomena
            }).ToListAsync(ct);

        var stanje = new Rezervacija { Status = osnovno.Status, Pocetak = osnovno.Pocetak, Kraj = osnovno.Kraj };
        var detail = new RezervacijaDetailResponse
        {
            Historija = historija,
            Akcije = RezervacijaStateMachine.SveAkcije(stanje, Vrijeme.UtcSada, _currentUser.IsAdmin, isVlasnik)
        };
        KopirajOsnovno(osnovno, detail);
        return detail;
    }

    public async Task<RezervacijaDetailResponse> InsertAsync(RezervacijaInsertRequest request, CancellationToken ct = default)
    {
        var sada = Vrijeme.UtcSada;
        var korisnikId = _currentUser.KorisnikId;
        var pocetak = Vrijeme.UUtc(request.Pocetak);
        var kraj = Vrijeme.UUtc(request.Kraj);
        ValidirajTermin(pocetak, kraj, sada);

        // Provjera zauzetosti i upis se izvršavaju u serializable transakciji kako dva istovremena
        // zahtjeva ne bi mogla rezervisati isti sto u istom terminu.
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var sto = await _db.Stolovi.Include(s => s.Kafic).ThenInclude(k => k.RadnoVrijeme)
            .FirstOrDefaultAsync(s => s.Id == request.StoId, ct) ?? throw new NotFoundException("Odabrani sto ne postoji.");

        if (!sto.Kafic.Aktivan || !sto.Aktivan)
        {
            throw new BusinessException("Odabrani sto trenutno nije dostupan za rezervacije.");
        }

        if (sto.TrenutnoZauzet && pocetak < sada.AddMinutes(AppConstants.ZauzetSadaBlokiraMinuta))
        {
            throw new ConflictException($"Sto {sto.Oznaka} je trenutno zauzet. Odaberite drugi sto ili kasniji termin.");
        }

        if (request.BrojOsoba > sto.BrojMjesta)
        {
            throw new BusinessException($"Sto {sto.Oznaka} ima {sto.BrojMjesta} mjesta, a prijavili ste {RezervacijaObavijesti.BrojGostiju(request.BrojOsoba)}. Odaberite veći sto.",
                nameof(RezervacijaInsertRequest.BrojOsoba));
        }

        ValidirajRadnoVrijeme(sto.Kafic, Vrijeme.ULokalno(pocetak), Vrijeme.ULokalno(kraj));

        var stoZauzet = await _db.Rezervacije.AnyAsync(r => r.StoId == sto.Id && r.Pocetak < kraj && r.Kraj > pocetak
            && RezervacijaStateMachine.AktivniStatusi.Contains(r.Status), ct);
        if (stoZauzet)
        {
            throw new ConflictException($"Sto {sto.Oznaka} je već rezervisan u odabranom terminu. Odaberite drugi sto ili termin.");
        }

        var korisnikZauzet = await _db.Rezervacije.AnyAsync(r => r.KorisnikId == korisnikId && r.Pocetak < kraj && r.Kraj > pocetak
            && RezervacijaStateMachine.AktivniStatusi.Contains(r.Status), ct);
        if (korisnikZauzet)
        {
            throw new ConflictException("Već imate aktivnu rezervaciju koja se vremenski preklapa sa ovim terminom.");
        }

        var rezervacija = new Rezervacija
        {
            Sifra = await GenerisiSifruAsync(sada, ct),
            KorisnikId = korisnikId,
            StoId = sto.Id,
            Pocetak = pocetak,
            Kraj = kraj,
            BrojOsoba = request.BrojOsoba,
            Napomena = string.IsNullOrWhiteSpace(request.Napomena) ? null : request.Napomena.Trim(),
            DatumKreiranja = sada
        };
        RezervacijaStateMachine.Inicijaliziraj(rezervacija, sada, korisnikId);
        _db.Rezervacije.Add(rezervacija);

        RezervacijaObavijesti.DodajNotifikaciju(_db, rezervacija, "Zahtjev poslan",
            $"Zahtjev za rezervaciju u „{sto.Kafic.Naziv}“ ({RezervacijaObavijesti.Termin(rezervacija)}, sto {sto.Oznaka}, " +
            $"{RezervacijaObavijesti.BrojGostiju(rezervacija.BrojOsoba)}) je poslan i čeka potvrdu.");

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await GetDetailAsync(rezervacija.Id, ct);
    }

    public Task<RezervacijaDetailResponse> PotvrdiAsync(int id, CancellationToken ct = default) =>
        PromijeniStatusAsync(id, AkcijaRezervacije.Potvrdi, null, null, (r, kafic) =>
            ("Rezervacija potvrđena", $"Vaša rezervacija u „{kafic}“ za {RezervacijaObavijesti.Termin(r)} (sto {r.Sto.Oznaka}, " +
                $"{RezervacijaObavijesti.BrojGostiju(r.BrojOsoba)}) je potvrđena. Vidimo se!", true), ct);

    public Task<RezervacijaDetailResponse> OdbijAsync(int id, OdbijanjeRequest request, CancellationToken ct = default) =>
        PromijeniStatusAsync(id, AkcijaRezervacije.Odbij, request.Razlog.Trim(), r => r.RazlogOdbijanja = request.Razlog.Trim(), (r, kafic) =>
            ("Rezervacija odbijena", $"Vaša rezervacija u „{kafic}“ za {RezervacijaObavijesti.Termin(r)} je odbijena. Razlog: {r.RazlogOdbijanja}", true), ct);

    public async Task<RezervacijaDetailResponse> OtkaziAsync(int id, OtkazivanjeRequest request, CancellationToken ct = default)
    {
        var razlog = await _db.RazloziOtkazivanja.AsNoTracking().FirstOrDefaultAsync(r => r.Id == request.RazlogOtkazivanjaId, ct)
            ?? throw new BusinessException("Odabrani razlog otkazivanja ne postoji. Odaberite razlog iz liste.");

        var napomena = string.IsNullOrWhiteSpace(request.Napomena) ? razlog.Naziv : $"{razlog.Naziv}: {request.Napomena.Trim()}";
        var otkazaoAdmin = _currentUser.IsAdmin;

        return await PromijeniStatusAsync(id, AkcijaRezervacije.Otkazi, napomena, r => r.RazlogOtkazivanjaId = razlog.Id, (r, kafic) =>
            otkazaoAdmin && r.KorisnikId != _currentUser.KorisnikId
                ? ("Rezervacija otkazana", $"Kafić „{kafic}“ je otkazao vašu rezervaciju za {RezervacijaObavijesti.Termin(r)}. Razlog: {napomena}", true)
                : ("Rezervacija otkazana", $"Otkazali ste rezervaciju u „{kafic}“ za {RezervacijaObavijesti.Termin(r)}.", false), ct);
    }

    public Task<RezervacijaDetailResponse> ZavrsiAsync(int id, CancellationToken ct = default) =>
        PromijeniStatusAsync(id, AkcijaRezervacije.Zavrsi, null, null, (r, kafic) =>
            ("Ocijeni posjetu", $"Kako vam je bilo u „{kafic}“? Ostavite recenziju za posjetu {Vrijeme.ULokalno(r.Pocetak):dd.MM.yyyy.}.", false), ct);

    /// <summary>
    /// Zajednički tok promjene statusa: učitavanje, provjera prava i pravila (state machine),
    /// audit zapis, notifikacija i e-mail.
    /// </summary>
    private async Task<RezervacijaDetailResponse> PromijeniStatusAsync(int id, AkcijaRezervacije akcija, string? napomena,
        Action<Rezervacija>? nakonPromjene, Func<Rezervacija, string, (string Naslov, string Tekst, bool Email)> obavijest, CancellationToken ct)
    {
        var r = await _db.Rezervacije.Include(x => x.Korisnik).Include(x => x.Sto).ThenInclude(s => s.Kafic)
            .FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Rezervacija nije pronađena.");

        var isVlasnik = r.KorisnikId == _currentUser.KorisnikId;
        if (!isVlasnik && !_currentUser.IsAdmin)
        {
            throw new ForbiddenException("Nemate pravo mijenjati ovu rezervaciju.");
        }

        RezervacijaStateMachine.Primijeni(r, akcija, Vrijeme.UtcSada, _currentUser.IsAdmin, isVlasnik, _currentUser.KorisnikId, napomena);
        nakonPromjene?.Invoke(r);

        var (naslov, tekst, saljiEmail) = obavijest(r, r.Sto.Kafic.Naziv);
        RezervacijaObavijesti.DodajNotifikaciju(_db, r, naslov, tekst);
        await _db.SaveChangesAsync(ct);

        if (saljiEmail)
        {
            await _publisher.PublishEmailSafeAsync(_logger, RezervacijaObavijesti.Email(r.Korisnik, naslov, tekst), ct);
        }

        return await GetDetailAsync(id, ct);
    }

    private static void ValidirajTermin(DateTime pocetak, DateTime kraj, DateTime sada)
    {
        if (kraj <= pocetak)
        {
            throw new BusinessException("Vrijeme odlaska mora biti nakon vremena dolaska.");
        }

        var trajanje = (kraj - pocetak).TotalMinutes;
        if (trajanje < AppConstants.MinTrajanjeRezervacijeMinuta || trajanje > AppConstants.MaxTrajanjeRezervacijeMinuta)
        {
            throw new BusinessException($"Rezervacija mora trajati između {AppConstants.MinTrajanjeRezervacijeMinuta} minuta i {AppConstants.MaxTrajanjeRezervacijeMinuta / 60} sati.");
        }

        if (pocetak <= sada)
        {
            throw new BusinessException("Termin mora biti u budućnosti.");
        }

        if (pocetak > sada.AddDays(AppConstants.MaxDanaUnaprijed))
        {
            throw new BusinessException($"Rezervacija je moguća najviše {AppConstants.MaxDanaUnaprijed} dana unaprijed.");
        }
    }

    private static void ValidirajRadnoVrijeme(Kafic kafic, DateTime pocetak, DateTime kraj)
    {
        var dan = DateHelper.DanUSedmici(pocetak);
        var rv = kafic.RadnoVrijeme.FirstOrDefault(x => x.DanUSedmici == dan);
        if (rv == null || rv.Zatvoreno)
        {
            throw new BusinessException($"Kafić ne radi u {KaficService.NazivDana(dan)}. Odaberite drugi datum.");
        }

        var odMinuta = DateHelper.MinuteOdPonoci(pocetak);
        int doMinuta;
        if (kraj.Date == pocetak.Date)
        {
            doMinuta = DateHelper.MinuteOdPonoci(kraj);
        }
        else if (kraj.Date == pocetak.Date.AddDays(1) && kraj.TimeOfDay == TimeSpan.Zero)
        {
            doMinuta = 24 * 60;
        }
        else
        {
            throw new BusinessException("Rezervacija mora početi i završiti istog dana.");
        }

        if (odMinuta < rv.OtvaraMinuta || doMinuta > rv.ZatvaraMinuta)
        {
            throw new BusinessException($"Termin mora biti unutar radnog vremena kafića ({DateHelper.FormatMinute(rv.OtvaraMinuta)}–{DateHelper.FormatMinute(rv.ZatvaraMinuta)}).");
        }
    }

    private async Task<string> GenerisiSifruAsync(DateTime sada, CancellationToken ct)
    {
        while (true)
        {
            var sifra = $"R-{sada:yyyy}-{RandomNumberGenerator.GetInt32(100000, 1000000)}";
            if (!await _db.Rezervacije.AnyAsync(r => r.Sifra == sifra, ct))
            {
                return sifra;
            }
        }
    }

    private static void KopirajOsnovno(RezervacijaResponse izvor, RezervacijaResponse cilj)
    {
        cilj.Id = izvor.Id;
        cilj.Sifra = izvor.Sifra;
        cilj.KorisnikId = izvor.KorisnikId;
        cilj.KorisnikImePrezime = izvor.KorisnikImePrezime;
        cilj.KorisnikEmail = izvor.KorisnikEmail;
        cilj.KaficId = izvor.KaficId;
        cilj.KaficNaziv = izvor.KaficNaziv;
        cilj.KaficImaSliku = izvor.KaficImaSliku;
        cilj.StoId = izvor.StoId;
        cilj.StoOznaka = izvor.StoOznaka;
        cilj.ZonaNaziv = izvor.ZonaNaziv;
        cilj.BrojMjestaStola = izvor.BrojMjestaStola;
        cilj.Pocetak = izvor.Pocetak;
        cilj.Kraj = izvor.Kraj;
        cilj.BrojOsoba = izvor.BrojOsoba;
        cilj.Napomena = izvor.Napomena;
        cilj.Status = izvor.Status;
        cilj.DatumKreiranja = izvor.DatumKreiranja;
        cilj.RazlogOdbijanja = izvor.RazlogOdbijanja;
        cilj.RazlogOtkazivanja = izvor.RazlogOtkazivanja;
        cilj.ImaRecenziju = izvor.ImaRecenziju;
    }
}
