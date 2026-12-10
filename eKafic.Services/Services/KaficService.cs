using System.Linq.Expressions;
using eKafic.Model.Exceptions;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using eKafic.Services.StateMachine;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Services;

public class KaficService : IKaficService
{
    private const int PregledInterval = 30;

    private readonly EKaficContext _db;
    private readonly ICurrentUserService _currentUser;

    public KaficService(EKaficContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Projekcija kafića za liste. Računa se u bazi u jednom upitu (ocjena, broj stolova,
    /// broj trenutno slobodnih stolova, da li je kafić u omiljenim).
    /// </summary>
    internal static Expression<Func<Kafic, KaficListResponse>> ListProjekcija(EKaficContext db, int korisnikId, DateTime sada)
    {
        // Radno vrijeme je zadano u lokalnom vremenu kafića, a termini rezervacija u UTC-u.
        var lokalno = Vrijeme.ULokalno(sada);
        var dan = DateHelper.DanUSedmici(lokalno);
        var minuta = DateHelper.MinuteOdPonoci(lokalno);

        return k => new KaficListResponse
        {
            Id = k.Id,
            Naziv = k.Naziv,
            Adresa = k.Adresa,
            GradId = k.GradId,
            GradNaziv = k.Grad.Naziv,
            ProsjecnaOcjena = k.Recenzije.Average(r => (double?)r.Ocjena) ?? 0,
            BrojRecenzija = k.Recenzije.Count,
            BrojStolova = k.Stolovi.Count(s => s.Aktivan),
            SlobodnihStolovaSada = k.RadnoVrijeme.Any(rv => rv.DanUSedmici == dan && !rv.Zatvoreno && rv.OtvaraMinuta <= minuta && rv.ZatvaraMinuta > minuta)
                ? k.Stolovi.Count(s => s.Aktivan && !s.TrenutnoZauzet && !s.Rezervacije.Any(r =>
                    RezervacijaStateMachine.AktivniStatusi.Contains(r.Status) && r.Pocetak <= sada && r.Kraj > sada))
                : 0,
            Aktivan = k.Aktivan,
            ImaSliku = k.Slika != null,
            JeOmiljeni = db.OmiljeniKafici.Any(o => o.KaficId == k.Id && o.KorisnikId == korisnikId),
            BrojRezervacija = k.Stolovi.SelectMany(s => s.Rezervacije).Count(),
            BrojRadnika = db.Korisnici.Count(x => x.KaficId == k.Id)
        };
    }

    public Task<PagedResult<KaficListResponse>> GetPagedAsync(KaficSearchObject search, CancellationToken ct = default)
    {
        var query = _db.Kafici.AsNoTracking().AsQueryable();

        if (!_currentUser.IsAdmin)
        {
            query = query.Where(k => k.Aktivan);
        }
        else if (search.Aktivan.HasValue)
        {
            query = query.Where(k => k.Aktivan == search.Aktivan.Value);
        }

        if (!string.IsNullOrWhiteSpace(search.Tekst))
        {
            var tekst = search.Tekst.Trim();
            query = query.Where(k => k.Naziv.Contains(tekst) || k.Adresa.Contains(tekst));
        }

        if (search.GradId.HasValue)
        {
            query = query.Where(k => k.GradId == search.GradId);
        }

        if (search.PogodnostId.HasValue)
        {
            query = query.Where(k => k.Pogodnosti.Any(p => p.PogodnostId == search.PogodnostId));
        }

        var sortirano = search.NajnovijiPrvo
            ? query.OrderByDescending(k => k.DatumKreiranja).ThenByDescending(k => k.Id)
            : query.OrderBy(k => k.Naziv);

        return sortirano
            .Select(ListProjekcija(_db, _currentUser.KorisnikId, Vrijeme.UtcSada))
            .ToPagedResultAsync(search, ct);
    }

    public async Task<KaficDetailResponse> GetDetailAsync(int id, CancellationToken ct = default)
    {
        var detail = await UcitajDetailAsync(id, ct);

        if (!_currentUser.IsAdmin && !detail.Aktivan)
        {
            throw new NotFoundException("Kafić nije pronađen.");
        }

        // Pregled je signal za sistem preporuke, pa se bilježi samo za goste (ulogu Korisnik).
        if (_currentUser.IsKorisnik)
        {
            await ZabiljeziPregledAsync(id, ct);
        }

        return detail;
    }

    public async Task<KaficDetailResponse> InsertAsync(KaficUpsertRequest request, CancellationToken ct = default)
    {
        await ValidirajAsync(request, ct);

        var kafic = new Kafic { DatumKreiranja = Vrijeme.UtcSada };
        Primijeni(kafic, request);
        kafic.RadnoVrijeme = request.RadnoVrijeme.Select(rv => new RadnoVrijeme
        {
            DanUSedmici = rv.DanUSedmici,
            OtvaraMinuta = rv.OtvaraMinuta,
            ZatvaraMinuta = rv.ZatvaraMinuta,
            Zatvoreno = rv.Zatvoreno
        }).ToList();
        kafic.Pogodnosti = request.PogodnostIds.Distinct().Select(p => new KaficPogodnost { PogodnostId = p }).ToList();

        if (request.SlikaBase64 != null)
        {
            kafic.Slika = ImageHelper.DecodeAndValidate(request.SlikaBase64);
        }

        _db.Kafici.Add(kafic);
        await _db.SaveChangesAsync(ct);
        return await UcitajDetailAsync(kafic.Id, ct);
    }

    public async Task<KaficDetailResponse> UpdateAsync(int id, KaficUpsertRequest request, CancellationToken ct = default)
    {
        var kafic = await _db.Kafici
            .Include(k => k.RadnoVrijeme)
            .Include(k => k.Pogodnosti)
            .FirstOrDefaultAsync(k => k.Id == id, ct) ?? throw new NotFoundException("Kafić nije pronađen.");

        await ValidirajAsync(request, ct);
        Primijeni(kafic, request);

        foreach (var rv in request.RadnoVrijeme)
        {
            var postojece = kafic.RadnoVrijeme.FirstOrDefault(x => x.DanUSedmici == rv.DanUSedmici);
            if (postojece == null)
            {
                postojece = new RadnoVrijeme { DanUSedmici = rv.DanUSedmici };
                kafic.RadnoVrijeme.Add(postojece);
            }

            postojece.OtvaraMinuta = rv.OtvaraMinuta;
            postojece.ZatvaraMinuta = rv.ZatvaraMinuta;
            postojece.Zatvoreno = rv.Zatvoreno;
        }

        var noviIds = request.PogodnostIds.Distinct().ToHashSet();
        foreach (var ukloni in kafic.Pogodnosti.Where(p => !noviIds.Contains(p.PogodnostId)).ToList())
        {
            kafic.Pogodnosti.Remove(ukloni);
        }

        foreach (var pogodnostId in noviIds.Where(p => kafic.Pogodnosti.All(x => x.PogodnostId != p)))
        {
            kafic.Pogodnosti.Add(new KaficPogodnost { KaficId = id, PogodnostId = pogodnostId });
        }

        if (request.SlikaBase64 != null)
        {
            kafic.Slika = ImageHelper.DecodeAndValidate(request.SlikaBase64);
        }

        await _db.SaveChangesAsync(ct);
        return await UcitajDetailAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var kafic = await _db.Kafici.FirstOrDefaultAsync(k => k.Id == id, ct) ?? throw new NotFoundException("Kafić nije pronađen.");

        var brojRezervacija = await _db.Rezervacije.CountAsync(r => r.Sto.KaficId == id, ct);
        if (brojRezervacija > 0)
        {
            throw new BusinessException($"Kafić „{kafic.Naziv}“ se ne može obrisati jer ima {brojRezervacija} rezervacija. Umjesto brisanja ga deaktivirajte.");
        }

        var brojRadnika = await _db.Korisnici.CountAsync(k => k.KaficId == id, ct);
        if (brojRadnika > 0)
        {
            throw new BusinessException($"Kafić „{kafic.Naziv}“ se ne može obrisati jer u njemu radi {brojRadnika} radnik(a). " +
                "Prvo radnicima promijenite kafić ili ulogu u sekciji Korisnici.");
        }

        // Zavisni zapisi bez historije rezervacija brišu se zajedno s kafićem (djeca prije roditelja).
        _db.Stolovi.RemoveRange(await _db.Stolovi.Where(s => s.KaficId == id).ToListAsync(ct));
        _db.OmiljeniKafici.RemoveRange(await _db.OmiljeniKafici.Where(o => o.KaficId == id).ToListAsync(ct));
        _db.PreglediKafica.RemoveRange(await _db.PreglediKafica.Where(p => p.KaficId == id).ToListAsync(ct));
        _db.Kafici.Remove(kafic);
        await _db.SaveChangesAsync(ct);
    }

    public Task<byte[]?> GetSlikaAsync(int id, CancellationToken ct = default) =>
        _db.Kafici.AsNoTracking().Where(k => k.Id == id).Select(k => k.Slika).FirstOrDefaultAsync(ct);

    public Task<byte[]?> GetGalerijaSlikaAsync(int kaficId, int slikaId, CancellationToken ct = default) =>
        _db.KaficiSlike.AsNoTracking().Where(s => s.Id == slikaId && s.KaficId == kaficId).Select(s => (byte[]?)s.Slika).FirstOrDefaultAsync(ct);

    public async Task<int> DodajGalerijaSlikuAsync(int kaficId, SlikaRequest request, CancellationToken ct = default)
    {
        if (!await _db.Kafici.AnyAsync(k => k.Id == kaficId, ct))
        {
            throw new NotFoundException("Kafić nije pronađen.");
        }

        var slika = new KaficSlika { KaficId = kaficId, Slika = ImageHelper.DecodeAndValidate(request.SlikaBase64), DatumDodavanja = Vrijeme.UtcSada };
        _db.KaficiSlike.Add(slika);
        await _db.SaveChangesAsync(ct);
        return slika.Id;
    }

    public async Task ObrisiGalerijaSlikuAsync(int kaficId, int slikaId, CancellationToken ct = default)
    {
        var slika = await _db.KaficiSlike.FirstOrDefaultAsync(s => s.Id == slikaId && s.KaficId == kaficId, ct)
            ?? throw new NotFoundException("Slika nije pronađena.");
        _db.KaficiSlike.Remove(slika);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> ToggleOmiljeniAsync(int kaficId, CancellationToken ct = default)
    {
        if (!await _db.Kafici.AnyAsync(k => k.Id == kaficId && k.Aktivan, ct))
        {
            throw new NotFoundException("Kafić nije pronađen.");
        }

        var korisnikId = _currentUser.KorisnikId;
        var postojeci = await _db.OmiljeniKafici.FirstOrDefaultAsync(o => o.KaficId == kaficId && o.KorisnikId == korisnikId, ct);
        if (postojeci != null)
        {
            _db.OmiljeniKafici.Remove(postojeci);
        }
        else
        {
            _db.OmiljeniKafici.Add(new OmiljeniKafic { KaficId = kaficId, KorisnikId = korisnikId, DatumDodavanja = Vrijeme.UtcSada });
        }

        await _db.SaveChangesAsync(ct);
        return postojeci == null;
    }

    public Task<PagedResult<KaficListResponse>> GetOmiljeniAsync(BaseSearchObject search, CancellationToken ct = default)
    {
        var korisnikId = _currentUser.KorisnikId;
        return _db.Kafici.AsNoTracking()
            .Where(k => k.Aktivan && _db.OmiljeniKafici.Any(o => o.KaficId == k.Id && o.KorisnikId == korisnikId))
            .OrderByDescending(k => _db.OmiljeniKafici.Where(o => o.KaficId == k.Id && o.KorisnikId == korisnikId).Max(o => o.DatumDodavanja))
            .Select(ListProjekcija(_db, korisnikId, Vrijeme.UtcSada))
            .ToPagedResultAsync(search, ct);
    }

    private async Task<KaficDetailResponse> UcitajDetailAsync(int id, CancellationToken ct)
    {
        var lista = await _db.Kafici.AsNoTracking().Where(k => k.Id == id)
            .Select(ListProjekcija(_db, _currentUser.KorisnikId, Vrijeme.UtcSada))
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Kafić nije pronađen.");

        var osnovno = await _db.Kafici.AsNoTracking().Where(k => k.Id == id)
            .Select(k => new { k.Opis, k.Telefon, k.Email, k.Latitude, k.Longitude })
            .FirstAsync(ct);

        var detail = new KaficDetailResponse
        {
            Id = lista.Id,
            Naziv = lista.Naziv,
            Adresa = lista.Adresa,
            GradId = lista.GradId,
            GradNaziv = lista.GradNaziv,
            ProsjecnaOcjena = lista.ProsjecnaOcjena,
            BrojRecenzija = lista.BrojRecenzija,
            BrojStolova = lista.BrojStolova,
            SlobodnihStolovaSada = lista.SlobodnihStolovaSada,
            Aktivan = lista.Aktivan,
            ImaSliku = lista.ImaSliku,
            JeOmiljeni = lista.JeOmiljeni,
            BrojRezervacija = lista.BrojRezervacija,
            BrojRadnika = lista.BrojRadnika,
            Opis = osnovno.Opis,
            Telefon = osnovno.Telefon,
            Email = osnovno.Email,
            Latitude = osnovno.Latitude,
            Longitude = osnovno.Longitude
        };

        detail.RadnoVrijeme = await _db.RadnaVremena.AsNoTracking().Where(r => r.KaficId == id).OrderBy(r => r.DanUSedmici)
            .Select(r => new RadnoVrijemeResponse
            {
                DanUSedmici = r.DanUSedmici,
                OtvaraMinuta = r.OtvaraMinuta,
                ZatvaraMinuta = r.ZatvaraMinuta,
                Zatvoreno = r.Zatvoreno
            }).ToListAsync(ct);

        detail.Pogodnosti = await _db.KaficiPogodnosti.AsNoTracking().Where(p => p.KaficId == id).OrderBy(p => p.Pogodnost.Naziv)
            .Select(p => new LookupResponse { Id = p.PogodnostId, Naziv = p.Pogodnost.Naziv }).ToListAsync(ct);

        detail.Zone = await _db.Stolovi.AsNoTracking().Where(s => s.KaficId == id && s.Aktivan)
            .Select(s => new LookupResponse { Id = s.ZonaId, Naziv = s.Zona.Naziv }).Distinct().OrderBy(z => z.Naziv).ToListAsync(ct);

        detail.GalerijaIds = await _db.KaficiSlike.AsNoTracking().Where(s => s.KaficId == id).OrderBy(s => s.Id)
            .Select(s => s.Id).ToListAsync(ct);

        return detail;
    }

    private async Task ZabiljeziPregledAsync(int kaficId, CancellationToken ct)
    {
        // Pregled se bilježi najviše jednom u 30 minuta po korisniku i kafiću (signal za recommender).
        var korisnikId = _currentUser.KorisnikId;
        var sada = Vrijeme.UtcSada;
        var granica = sada.AddMinutes(-PregledInterval);
        if (!await _db.PreglediKafica.AnyAsync(p => p.KorisnikId == korisnikId && p.KaficId == kaficId && p.Datum > granica, ct))
        {
            _db.PreglediKafica.Add(new PregledKafica { KorisnikId = korisnikId, KaficId = kaficId, Datum = sada });
            await _db.SaveChangesAsync(ct);
        }
    }

    private async Task ValidirajAsync(KaficUpsertRequest request, CancellationToken ct)
    {
        if (!await _db.Gradovi.AnyAsync(g => g.Id == request.GradId, ct))
        {
            throw new BusinessException("Odabrani grad ne postoji. Odaberite grad iz liste.", nameof(KaficUpsertRequest.GradId));
        }

        var pogodnosti = request.PogodnostIds.Distinct().ToList();
        if (pogodnosti.Count > 0 && await _db.Pogodnosti.CountAsync(p => pogodnosti.Contains(p.Id), ct) != pogodnosti.Count)
        {
            throw new BusinessException("Jedna ili više odabranih pogodnosti ne postoji. Osvježite listu pogodnosti.", nameof(KaficUpsertRequest.PogodnostIds));
        }

        if (request.RadnoVrijeme.Select(r => r.DanUSedmici).Distinct().Count() != 7)
        {
            throw new BusinessException("Radno vrijeme mora biti uneseno tačno jednom za svaki dan (ponedjeljak–nedjelja).",
                nameof(KaficUpsertRequest.RadnoVrijeme));
        }

        var neispravan = request.RadnoVrijeme.FirstOrDefault(r => !r.Zatvoreno && r.ZatvaraMinuta <= r.OtvaraMinuta);
        if (neispravan != null)
        {
            throw new BusinessException($"Za {NazivDana(neispravan.DanUSedmici)} vrijeme zatvaranja mora biti nakon vremena otvaranja.",
                nameof(KaficUpsertRequest.RadnoVrijeme));
        }
    }

    private static void Primijeni(Kafic kafic, KaficUpsertRequest request)
    {
        kafic.Naziv = request.Naziv.Trim();
        kafic.Opis = string.IsNullOrWhiteSpace(request.Opis) ? null : request.Opis.Trim();
        kafic.Adresa = request.Adresa.Trim();
        kafic.GradId = request.GradId;
        kafic.Latitude = request.Latitude;
        kafic.Longitude = request.Longitude;
        kafic.Telefon = request.Telefon.Trim();
        kafic.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        kafic.Aktivan = request.Aktivan;
    }

    internal static string NazivDana(int dan) => dan switch
    {
        1 => "ponedjeljak",
        2 => "utorak",
        3 => "srijedu",
        4 => "četvrtak",
        5 => "petak",
        6 => "subotu",
        _ => "nedjelju"
    };
}
