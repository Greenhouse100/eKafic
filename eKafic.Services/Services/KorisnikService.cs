using eKafic.Model.Constants;
using eKafic.Model.Exceptions;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Services;

/// <summary>Administracija korisnika (samo administrator; stara lozinka nije potrebna).</summary>
public class KorisnikService : IKorisnikService
{
    private readonly EKaficContext _db;
    private readonly ICurrentUserService _currentUser;

    public KorisnikService(EKaficContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public Task<PagedResult<KorisnikResponse>> GetPagedAsync(KorisnikSearchObject search, CancellationToken ct = default)
    {
        var query = _db.Korisnici.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search.Tekst))
        {
            var tekst = search.Tekst.Trim();
            query = query.Where(k => (k.Ime + " " + k.Prezime).Contains(tekst) || k.Email.Contains(tekst) || k.KorisnickoIme.Contains(tekst));
        }

        if (search.Aktivan.HasValue)
        {
            query = query.Where(k => k.Aktivan == search.Aktivan.Value);
        }

        if (!string.IsNullOrWhiteSpace(search.Uloga))
        {
            query = query.Where(k => k.Uloge.Any(u => u.Uloga.Naziv == search.Uloga));
        }

        return query.OrderBy(k => k.Prezime).ThenBy(k => k.Ime).Select(KorisnikMapper.Projekcija).ToPagedResultAsync(search, ct);
    }

    public async Task<KorisnikResponse> GetByIdAsync(int id, CancellationToken ct = default) =>
        await _db.Korisnici.AsNoTracking().Where(k => k.Id == id).Select(KorisnikMapper.Projekcija).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Korisnik nije pronađen.");

    public async Task<KorisnikResponse> UpdateAsync(int id, KorisnikAdminUpdateRequest request, CancellationToken ct = default)
    {
        var korisnik = await _db.Korisnici.Include(k => k.Uloge).ThenInclude(u => u.Uloga).FirstOrDefaultAsync(k => k.Id == id, ct)
            ?? throw new NotFoundException("Korisnik nije pronađen.");

        if (!Roles.Sve.Contains(request.Uloga))
        {
            throw new BusinessException("Odaberite ulogu iz liste (Administrator, Radnik ili Korisnik).", nameof(KorisnikAdminUpdateRequest.Uloga));
        }

        var jeAdmin = korisnik.Uloge.Any(u => u.Uloga.Naziv == Roles.Admin);
        var ostajeAktivanAdmin = request.Aktivan && request.Uloga == Roles.Admin;

        if (korisnik.Id == _currentUser.KorisnikId && !ostajeAktivanAdmin)
        {
            throw new BusinessException("Ne možete deaktivirati vlastiti nalog niti sebi ukloniti ulogu administratora.");
        }

        if (jeAdmin && !ostajeAktivanAdmin
            && await _db.Korisnici.CountAsync(k => k.Aktivan && k.Uloge.Any(u => u.Uloga.Naziv == Roles.Admin), ct) <= 1)
        {
            throw new BusinessException("Sistem mora imati barem jednog aktivnog administratora.");
        }

        int? kaficId = null;
        if (request.Uloga == Roles.Radnik)
        {
            if (request.KaficId == null || !await _db.Kafici.AnyAsync(k => k.Id == request.KaficId, ct))
            {
                throw new BusinessException("Za ulogu Radnik odaberite kafić u kojem korisnik radi.", nameof(KorisnikAdminUpdateRequest.KaficId));
            }

            kaficId = request.KaficId;
        }

        await KorisnikUpdateHelper.PrimijeniAsync(_db, korisnik, request, ct);
        korisnik.Aktivan = request.Aktivan;
        korisnik.KaficId = kaficId;

        // Korisnik ima jednu ulogu; pri promjeni se stara uloga zamjenjuje novom.
        if (korisnik.Uloge.Count != 1 || korisnik.Uloge.First().Uloga.Naziv != request.Uloga)
        {
            var uloga = await _db.Uloge.FirstAsync(u => u.Naziv == request.Uloga, ct);
            korisnik.Uloge.Clear();
            korisnik.Uloge.Add(new KorisnikUloga { UlogaId = uloga.Id });
        }

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }
}
