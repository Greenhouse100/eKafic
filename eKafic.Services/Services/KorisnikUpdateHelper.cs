using eKafic.Model.Exceptions;
using eKafic.Model.Requests;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Services;

internal static class KorisnikUpdateHelper
{
    /// <summary>Zajednička pravila za izmjenu korisnika (profil i administracija).</summary>
    public static async Task PrimijeniAsync(EKaficContext db, Korisnik korisnik, KorisnikBaseUpdateRequest request, CancellationToken ct)
    {
        if (await db.Korisnici.AnyAsync(k => k.Email == request.Email && k.Id != korisnik.Id, ct))
        {
            throw new ConflictException("Već postoji drugi nalog sa ovom e-mail adresom.", nameof(KorisnikBaseUpdateRequest.Email));
        }

        if (request.GradId.HasValue && !await db.Gradovi.AnyAsync(g => g.Id == request.GradId, ct))
        {
            throw new BusinessException("Odabrani grad ne postoji. Odaberite grad iz liste.", nameof(KorisnikBaseUpdateRequest.GradId));
        }

        korisnik.Ime = request.Ime.Trim();
        korisnik.Prezime = request.Prezime.Trim();
        korisnik.Email = request.Email.Trim();
        korisnik.Telefon = string.IsNullOrWhiteSpace(request.Telefon) ? null : request.Telefon.Trim();
        korisnik.GradId = request.GradId;

        if (!string.IsNullOrEmpty(request.NovaLozinka))
        {
            korisnik.LozinkaSalt = PasswordHelper.GenerateSalt();
            korisnik.LozinkaHash = PasswordHelper.Hash(request.NovaLozinka, korisnik.LozinkaSalt);
        }
    }
}
