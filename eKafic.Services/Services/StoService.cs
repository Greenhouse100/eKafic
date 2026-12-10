using System.Linq.Expressions;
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

namespace eKafic.Services.Services;

public class StoService : IStoService
{
    private readonly EKaficContext _db;
    private readonly ICurrentUserService _currentUser;

    public StoService(EKaficContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    private static Expression<Func<Sto, StoResponse>> Projekcija(DateTime sada) => s => new StoResponse
    {
        Id = s.Id,
        KaficId = s.KaficId,
        ZonaId = s.ZonaId,
        ZonaNaziv = s.Zona.Naziv,
        OblikStolaId = s.OblikStolaId,
        OblikNaziv = s.OblikStola.Naziv,
        Oznaka = s.Oznaka,
        BrojMjesta = s.BrojMjesta,
        PozicijaX = s.PozicijaX,
        PozicijaY = s.PozicijaY,
        Aktivan = s.Aktivan,
        BrojBuducihRezervacija = s.Rezervacije.Count(r =>
            RezervacijaStateMachine.AktivniStatusi.Contains(r.Status) && r.Kraj > sada),
        BrojRezervacija = s.Rezervacije.Count,
        TrenutnoZauzet = s.TrenutnoZauzet,
        ZauzetOd = s.ZauzetOd
    };

    public Task<PagedResult<StoResponse>> GetPagedAsync(StoSearchObject search, CancellationToken ct = default)
    {
        var query = _db.Stolovi.AsNoTracking().AsQueryable();

        if (search.KaficId.HasValue)
        {
            query = query.Where(s => s.KaficId == search.KaficId);
        }

        if (search.ZonaId.HasValue)
        {
            query = query.Where(s => s.ZonaId == search.ZonaId);
        }

        if (!string.IsNullOrWhiteSpace(search.Tekst))
        {
            query = query.Where(s => s.Oznaka.Contains(search.Tekst.Trim()));
        }

        return query.OrderBy(s => s.Oznaka).Select(Projekcija(Vrijeme.UtcSada)).ToPagedResultAsync(search, ct);
    }

    public async Task<StoResponse> GetByIdAsync(int id, CancellationToken ct = default) =>
        await _db.Stolovi.AsNoTracking().Where(s => s.Id == id).Select(Projekcija(Vrijeme.UtcSada)).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Sto nije pronađen.");

    public async Task<StoResponse> InsertAsync(StoUpsertRequest request, CancellationToken ct = default)
    {
        await ProvjeriPravoNaKaficAsync(request.KaficId, ct);
        await ValidirajAsync(request, null, ct);
        var sto = new Sto();
        Primijeni(sto, request);
        _db.Stolovi.Add(sto);
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(sto.Id, ct);
    }

    public async Task<StoResponse> UpdateAsync(int id, StoUpsertRequest request, CancellationToken ct = default)
    {
        var sto = await _db.Stolovi.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("Sto nije pronađen.");
        await ProvjeriPravoNaKaficAsync(sto.KaficId, ct);
        if (sto.KaficId != request.KaficId)
        {
            throw new BusinessException("Sto se ne može premjestiti u drugi kafić.");
        }

        await ValidirajAsync(request, id, ct);

        if (request.BrojMjesta < sto.BrojMjesta)
        {
            var sada = Vrijeme.UtcSada;
            var konflikt = await _db.Rezervacije.AnyAsync(r => r.StoId == id && r.Kraj > sada && r.BrojOsoba > request.BrojMjesta
                && RezervacijaStateMachine.AktivniStatusi.Contains(r.Status), ct);
            if (konflikt)
            {
                throw new BusinessException("Broj mjesta se ne može smanjiti jer postoje buduće rezervacije sa većim brojem gostiju.",
                    nameof(StoUpsertRequest.BrojMjesta));
            }
        }

        Primijeni(sto, request);
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var sto = await _db.Stolovi.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("Sto nije pronađen.");
        await ProvjeriPravoNaKaficAsync(sto.KaficId, ct);

        var sada = Vrijeme.UtcSada;
        var buducih = await _db.Rezervacije.CountAsync(r => r.StoId == id && r.Kraj > sada
            && RezervacijaStateMachine.AktivniStatusi.Contains(r.Status), ct);
        if (buducih > 0)
        {
            throw new BusinessException($"Sto {sto.Oznaka} se ne može obrisati jer ima {buducih} buduće rezervacije. Umjesto brisanja ga deaktivirajte.");
        }

        if (await _db.Rezervacije.AnyAsync(r => r.StoId == id, ct))
        {
            throw new BusinessException($"Sto {sto.Oznaka} se ne može obrisati jer se koristi u historiji rezervacija. Umjesto brisanja ga deaktivirajte.");
        }

        _db.Stolovi.Remove(sto);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<StoDostupnostResponse>> GetDostupnostAsync(StoDostupnostSearchObject search, CancellationToken ct = default)
    {
        var pocetak = Vrijeme.UUtc(search.Pocetak);
        var kraj = Vrijeme.UUtc(search.Kraj);
        if (kraj <= pocetak)
        {
            throw new BusinessException("Vrijeme odlaska mora biti nakon vremena dolaska.");
        }

        if (!await _db.Kafici.AnyAsync(k => k.Id == search.KaficId && k.Aktivan, ct))
        {
            throw new NotFoundException("Kafić nije pronađen.");
        }

        var sada = Vrijeme.UtcSada;
        var stranica = await _db.Stolovi.AsNoTracking().Where(s => s.KaficId == search.KaficId)
            .OrderBy(s => s.Oznaka).Select(Projekcija(sada)).ToPagedResultAsync(search, ct);

        // Sto koji je radnik označio zauzetim nije dostupan za termine koji počinju uskoro.
        var zauzetSadaVazi = pocetak < sada.AddMinutes(AppConstants.ZauzetSadaBlokiraMinuta);

        var stoIds = stranica.Items.Select(s => s.Id).ToList();
        var zauzetiIds = await _db.Rezervacije.AsNoTracking()
            .Where(r => stoIds.Contains(r.StoId) && r.Pocetak < kraj && r.Kraj > pocetak
                && RezervacijaStateMachine.AktivniStatusi.Contains(r.Status))
            .Select(r => r.StoId).Distinct().ToListAsync(ct);

        return new PagedResult<StoDostupnostResponse>
        {
            Items = stranica.Items.Select(s => new StoDostupnostResponse
            {
                Id = s.Id,
                KaficId = s.KaficId,
                ZonaId = s.ZonaId,
                ZonaNaziv = s.ZonaNaziv,
                OblikStolaId = s.OblikStolaId,
                OblikNaziv = s.OblikNaziv,
                Oznaka = s.Oznaka,
                BrojMjesta = s.BrojMjesta,
                PozicijaX = s.PozicijaX,
                PozicijaY = s.PozicijaY,
                Aktivan = s.Aktivan,
                BrojBuducihRezervacija = s.BrojBuducihRezervacija,
                BrojRezervacija = s.BrojRezervacija,
                TrenutnoZauzet = s.TrenutnoZauzet,
                ZauzetOd = s.ZauzetOd,
                Status = !s.Aktivan ? StatusStola.Neaktivan
                    : zauzetiIds.Contains(s.Id) || (s.TrenutnoZauzet && zauzetSadaVazi) ? StatusStola.Zauzet
                    : s.BrojMjesta < search.BrojOsoba ? StatusStola.PremaloMjesta
                    : StatusStola.Slobodan
            }).ToList(),
            TotalCount = stranica.TotalCount,
            Page = stranica.Page,
            PageSize = stranica.PageSize
        };
    }

    public async Task<StoResponse> PromijeniZauzetostAsync(int id, ZauzetostRequest request, CancellationToken ct = default)
    {
        var sto = await _db.Stolovi.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("Sto nije pronađen.");
        await ProvjeriPravoNaKaficAsync(sto.KaficId, ct);

        if (request.Zauzet && !sto.Aktivan)
        {
            throw new BusinessException($"Sto {sto.Oznaka} nije aktivan, pa se ne može označiti zauzetim.");
        }

        // Ponovno slanje istog stanja ne pravi novi zapis u evidenciji.
        if (sto.TrenutnoZauzet != request.Zauzet)
        {
            var sada = Vrijeme.UtcSada;
            sto.TrenutnoZauzet = request.Zauzet;
            sto.ZauzetOd = request.Zauzet ? sada : null;
            _db.ZauzetostiStolova.Add(new ZauzetostStola { StoId = sto.Id, Zauzet = request.Zauzet, Datum = sada, KorisnikId = _currentUser.KorisnikId });
            await _db.SaveChangesAsync(ct);
        }

        return await GetByIdAsync(id, ct);
    }

    /// <summary>Administrator uređuje sve kafiće, a radnik samo stolove kafića u kojem radi.</summary>
    private async Task ProvjeriPravoNaKaficAsync(int kaficId, CancellationToken ct)
    {
        if (_currentUser.IsAdmin)
        {
            return;
        }

        var kaficRadnika = _currentUser.IsRadnik
            ? await _db.Korisnici.AsNoTracking().Where(k => k.Id == _currentUser.KorisnikId).Select(k => k.KaficId).FirstOrDefaultAsync(ct)
            : null;

        if (kaficRadnika != kaficId)
        {
            throw new ForbiddenException("Možete uređivati samo stolove kafića u kojem radite.");
        }
    }

    private async Task ValidirajAsync(StoUpsertRequest request, int? id, CancellationToken ct)
    {
        if (!await _db.Kafici.AnyAsync(k => k.Id == request.KaficId, ct))
        {
            throw new BusinessException("Odabrani kafić ne postoji.");
        }

        if (!await _db.Zone.AnyAsync(z => z.Id == request.ZonaId, ct))
        {
            throw new BusinessException("Odabrana zona ne postoji. Odaberite zonu iz liste.", nameof(StoUpsertRequest.ZonaId));
        }

        if (!await _db.ObliciStola.AnyAsync(o => o.Id == request.OblikStolaId, ct))
        {
            throw new BusinessException("Odabrani oblik stola ne postoji. Odaberite oblik iz liste.", nameof(StoUpsertRequest.OblikStolaId));
        }

        var oznaka = request.Oznaka.Trim();
        if (await _db.Stolovi.AnyAsync(s => s.KaficId == request.KaficId && s.Oznaka == oznaka && s.Id != id, ct))
        {
            throw new ConflictException($"Sto sa oznakom „{oznaka}“ već postoji u ovom kafiću.", nameof(StoUpsertRequest.Oznaka));
        }
    }

    private static void Primijeni(Sto sto, StoUpsertRequest request)
    {
        sto.KaficId = request.KaficId;
        sto.ZonaId = request.ZonaId;
        sto.OblikStolaId = request.OblikStolaId;
        sto.Oznaka = request.Oznaka.Trim();
        sto.BrojMjesta = request.BrojMjesta;
        sto.PozicijaX = request.PozicijaX;
        sto.PozicijaY = request.PozicijaY;
        sto.Aktivan = request.Aktivan;
    }
}
