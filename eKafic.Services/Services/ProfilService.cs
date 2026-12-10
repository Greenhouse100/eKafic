using eKafic.Model.Exceptions;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Services;

/// <summary>Podaci prijavljenog korisnika (korisnik se uvijek određuje iz JWT tokena).</summary>
public class ProfilService : IProfilService
{
    private readonly EKaficContext _db;
    private readonly ICurrentUserService _currentUser;

    public ProfilService(EKaficContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public Task<KorisnikResponse> GetAsync(CancellationToken ct = default) =>
        _db.Korisnici.AsNoTracking().Where(k => k.Id == _currentUser.KorisnikId).Select(KorisnikMapper.Projekcija).FirstAsync(ct);

    public async Task<KorisnikResponse> UpdateAsync(ProfilUpdateRequest request, CancellationToken ct = default)
    {
        var korisnik = await _db.Korisnici.FirstAsync(k => k.Id == _currentUser.KorisnikId, ct);

        // Korisnik koji mijenja vlastitu lozinku mora potvrditi trenutnu lozinku.
        if (!string.IsNullOrEmpty(request.NovaLozinka)
            && (string.IsNullOrEmpty(request.StaraLozinka)
                || !PasswordHelper.Verify(request.StaraLozinka, korisnik.LozinkaSalt, korisnik.LozinkaHash)))
        {
            throw new BusinessException("Za promjenu lozinke unesite ispravnu trenutnu lozinku.", nameof(ProfilUpdateRequest.StaraLozinka));
        }

        await KorisnikUpdateHelper.PrimijeniAsync(_db, korisnik, request, ct);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(ct);
    }

    public async Task UpdateSlikaAsync(SlikaRequest request, CancellationToken ct = default)
    {
        var korisnik = await _db.Korisnici.FirstAsync(k => k.Id == _currentUser.KorisnikId, ct);
        korisnik.Slika = ImageHelper.DecodeAndValidate(request.SlikaBase64);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<byte[]?> GetSlikaAsync(int korisnikId, CancellationToken ct = default)
    {
        // Ownership provjera: korisnik vidi samo svoju sliku, administrator sve.
        if (korisnikId != _currentUser.KorisnikId && !_currentUser.IsAdmin)
        {
            throw new ForbiddenException("Nemate pravo pristupa slici drugog korisnika.");
        }

        return await _db.Korisnici.AsNoTracking().Where(k => k.Id == korisnikId).Select(k => k.Slika).FirstOrDefaultAsync(ct);
    }
}
