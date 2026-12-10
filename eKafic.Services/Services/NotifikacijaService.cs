using eKafic.Model.Exceptions;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Services;

/// <summary>In-app obavijesti; korisnik vidi i označava samo vlastite obavijesti.</summary>
public class NotifikacijaService : INotifikacijaService
{
    private readonly EKaficContext _db;
    private readonly ICurrentUserService _currentUser;

    public NotifikacijaService(EKaficContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public Task<PagedResult<NotifikacijaResponse>> GetMojeAsync(BaseSearchObject search, CancellationToken ct = default)
    {
        var korisnikId = _currentUser.KorisnikId;
        return _db.Notifikacije.AsNoTracking().Where(n => n.KorisnikId == korisnikId)
            .OrderByDescending(n => n.Datum).ThenByDescending(n => n.Id)
            .Select(n => new NotifikacijaResponse
            {
                Id = n.Id,
                Naslov = n.Naslov,
                Tekst = n.Tekst,
                Datum = n.Datum,
                Procitana = n.Procitana,
                RezervacijaId = n.RezervacijaId
            }).ToPagedResultAsync(search, ct);
    }

    public Task<int> GetBrojNeprocitanihAsync(CancellationToken ct = default)
    {
        var korisnikId = _currentUser.KorisnikId;
        return _db.Notifikacije.CountAsync(n => n.KorisnikId == korisnikId && !n.Procitana, ct);
    }

    public async Task OznaciProcitanuAsync(int id, CancellationToken ct = default)
    {
        var notifikacija = await _db.Notifikacije.FirstOrDefaultAsync(n => n.Id == id, ct)
            ?? throw new NotFoundException("Obavijest nije pronađena.");

        if (notifikacija.KorisnikId != _currentUser.KorisnikId)
        {
            throw new ForbiddenException("Možete označiti samo vlastite obavijesti.");
        }

        notifikacija.Procitana = true;
        await _db.SaveChangesAsync(ct);
    }

    public async Task OznaciSveProcitaneAsync(CancellationToken ct = default)
    {
        var korisnikId = _currentUser.KorisnikId;
        await _db.Notifikacije.Where(n => n.KorisnikId == korisnikId && !n.Procitana)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Procitana, true), ct);
    }
}
