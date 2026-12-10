using System.Security.Cryptography;
using eKafic.Model.Constants;
using eKafic.Model.Exceptions;
using eKafic.Model.Messages;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace eKafic.Services.Services;

public class AuthService : IAuthService
{
    private readonly EKaficContext _db;
    private readonly IMemoryCache _cache;
    private readonly IMessagePublisher _publisher;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<AuthService> _logger;

    public AuthService(EKaficContext db, IMemoryCache cache, IMessagePublisher publisher, ICurrentUserService currentUser,
        ILogger<AuthService> logger)
    {
        _db = db;
        _cache = cache;
        _publisher = publisher;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<KorisnikResponse> ProvjeriPristupneAsync(LoginRequest request, CancellationToken ct = default)
    {
        var korisnik = await _db.Korisnici.AsNoTracking()
            .FirstOrDefaultAsync(k => k.KorisnickoIme == request.KorisnickoIme, ct);

        if (korisnik == null || !PasswordHelper.Verify(request.Lozinka, korisnik.LozinkaSalt, korisnik.LozinkaHash))
        {
            throw new UnauthorizedAppException("Pogrešno korisničko ime ili lozinka.");
        }

        if (!korisnik.Aktivan)
        {
            throw new UnauthorizedAppException("Korisnički nalog je deaktiviran. Obratite se administratoru.");
        }

        return await _db.Korisnici.AsNoTracking().Where(k => k.Id == korisnik.Id).Select(KorisnikMapper.Projekcija).FirstAsync(ct);
    }

    public async Task<KorisnikResponse> RegistrujAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (await _db.Korisnici.AnyAsync(k => k.KorisnickoIme == request.KorisnickoIme, ct))
        {
            throw new ConflictException("Korisničko ime je zauzeto. Odaberite drugo korisničko ime.", nameof(RegisterRequest.KorisnickoIme));
        }

        if (await _db.Korisnici.AnyAsync(k => k.Email == request.Email, ct))
        {
            throw new ConflictException("Već postoji nalog sa ovom e-mail adresom.", nameof(RegisterRequest.Email));
        }

        if (request.GradId.HasValue && !await _db.Gradovi.AnyAsync(g => g.Id == request.GradId, ct))
        {
            throw new BusinessException("Odabrani grad ne postoji. Odaberite grad iz liste.", nameof(RegisterRequest.GradId));
        }

        // Uloga se nikada ne prima od klijenta: svaki registrovani korisnik dobija ulogu "Korisnik".
        var uloga = await _db.Uloge.FirstAsync(u => u.Naziv == Roles.Korisnik, ct);
        var salt = PasswordHelper.GenerateSalt();
        var korisnik = new Korisnik
        {
            Ime = request.Ime.Trim(),
            Prezime = request.Prezime.Trim(),
            Email = request.Email.Trim(),
            KorisnickoIme = request.KorisnickoIme.Trim(),
            Telefon = string.IsNullOrWhiteSpace(request.Telefon) ? null : request.Telefon.Trim(),
            GradId = request.GradId,
            LozinkaSalt = salt,
            LozinkaHash = PasswordHelper.Hash(request.Lozinka, salt),
            Aktivan = true,
            DatumRegistracije = Vrijeme.UtcSada
        };
        korisnik.Uloge.Add(new KorisnikUloga { UlogaId = uloga.Id });

        _db.Korisnici.Add(korisnik);
        await _db.SaveChangesAsync(ct);

        await _publisher.PublishEmailSafeAsync(_logger, new EmailMessage
        {
            To = korisnik.Email,
            ToName = $"{korisnik.Ime} {korisnik.Prezime}",
            Subject = "Dobrodošli u eKafić",
            Body = $"Zdravo {korisnik.Ime},\n\nvaš nalog na eKafić aplikaciji je uspješno kreiran. " +
                   "Sada možete pregledati kafiće i rezervisati mjesto.\n\neKafić tim"
        }, ct);

        return await _db.Korisnici.AsNoTracking().Where(k => k.Id == korisnik.Id).Select(KorisnikMapper.Projekcija).FirstAsync(ct);
    }

    public async Task OdjaviAsync(CancellationToken ct = default)
    {
        var jti = _currentUser.TokenId;
        var istice = _currentUser.TokenIstice;
        if (!await _db.OpozvaniTokeni.AnyAsync(t => t.Jti == jti, ct))
        {
            _db.OpozvaniTokeni.Add(new OpozvaniToken { Jti = jti, Istice = istice, KorisnikId = _currentUser.KorisnikId });

            // Istekli opozvani tokeni više nisu potrebni.
            var istekli = await _db.OpozvaniTokeni.Where(t => t.Istice < Vrijeme.UtcSada).ToListAsync(ct);
            _db.OpozvaniTokeni.RemoveRange(istekli);

            await _db.SaveChangesAsync(ct);
        }

        _cache.Set(TokenCacheKey(jti), true, istice);
    }

    public async Task<bool> JeTokenOpozvanAsync(string jti, CancellationToken ct = default)
    {
        if (_cache.TryGetValue(TokenCacheKey(jti), out bool opozvan))
        {
            return opozvan;
        }

        opozvan = await _db.OpozvaniTokeni.AsNoTracking().AnyAsync(t => t.Jti == jti, ct);
        _cache.Set(TokenCacheKey(jti), opozvan, TimeSpan.FromMinutes(5));
        return opozvan;
    }

    public async Task ZatraziResetLozinkeAsync(ForgotPasswordRequest request, CancellationToken ct = default)
    {
        var korisnik = await _db.Korisnici.FirstOrDefaultAsync(k => k.Email == request.Email && k.Aktivan, ct);
        if (korisnik == null)
        {
            // Ne otkrivamo da li e-mail postoji u sistemu.
            _logger.LogInformation("Zatražen reset lozinke za nepostojeći e-mail.");
            return;
        }

        var kod = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        korisnik.ResetKodHash = PasswordHelper.Hash(kod, korisnik.LozinkaSalt);
        korisnik.ResetKodIstice = Vrijeme.UtcSada.AddMinutes(AppConstants.ResetKodTrajanjeMinuta);
        await _db.SaveChangesAsync(ct);
        _cache.Remove(ResetPokusajiCacheKey(korisnik.Id));

        await _publisher.PublishEmailSafeAsync(_logger, new EmailMessage
        {
            To = korisnik.Email,
            ToName = $"{korisnik.Ime} {korisnik.Prezime}",
            Subject = "eKafić – kod za reset lozinke",
            Body = $"Zdravo {korisnik.Ime},\n\nvaš kod za reset lozinke je: {kod}\n" +
                   $"Kod važi {AppConstants.ResetKodTrajanjeMinuta} minuta.\n\n" +
                   "Ako niste tražili reset lozinke, zanemarite ovu poruku.\n\neKafić tim"
        }, ct);
    }

    public async Task ResetujLozinkuAsync(ResetPasswordRequest request, CancellationToken ct = default)
    {
        var korisnik = await _db.Korisnici.FirstOrDefaultAsync(k => k.Email == request.Email && k.Aktivan, ct);
        if (korisnik?.ResetKodHash == null || korisnik.ResetKodIstice < Vrijeme.UtcSada)
        {
            throw new BusinessException("Kod je neispravan ili je istekao. Zatražite novi kod.", nameof(ResetPasswordRequest.Kod));
        }

        if (!PasswordHelper.Verify(request.Kod, korisnik.LozinkaSalt, korisnik.ResetKodHash))
        {
            throw await ZabiljeziPogresanKodAsync(korisnik, ct);
        }

        korisnik.LozinkaSalt = PasswordHelper.GenerateSalt();
        korisnik.LozinkaHash = PasswordHelper.Hash(request.NovaLozinka, korisnik.LozinkaSalt);
        korisnik.ResetKodHash = null;
        korisnik.ResetKodIstice = null;
        await _db.SaveChangesAsync(ct);
        _cache.Remove(ResetPokusajiCacheKey(korisnik.Id));
    }

    /// <summary>
    /// Broji pogrešne unose koda i vraća grešku za korisnika; nakon AppConstants.ResetKodMaxPokusaja
    /// kod se poništava kako se šestocifreni kod ne bi mogao pogoditi isprobavanjem.
    /// </summary>
    private async Task<BusinessException> ZabiljeziPogresanKodAsync(Korisnik korisnik, CancellationToken ct)
    {
        var kljuc = ResetPokusajiCacheKey(korisnik.Id);
        var pokusaji = _cache.Get<int>(kljuc) + 1;

        if (pokusaji >= AppConstants.ResetKodMaxPokusaja)
        {
            korisnik.ResetKodHash = null;
            korisnik.ResetKodIstice = null;
            await _db.SaveChangesAsync(ct);
            _cache.Remove(kljuc);
            _logger.LogWarning("Kod za reset lozinke korisnika {KorisnikId} je poništen nakon {Broj} pogrešnih unosa.", korisnik.Id, pokusaji);
            return new BusinessException("Kod je previše puta unesen pogrešno i više ne važi. Zatražite novi kod.", nameof(ResetPasswordRequest.Kod));
        }

        _cache.Set(kljuc, pokusaji, TimeSpan.FromMinutes(AppConstants.ResetKodTrajanjeMinuta));
        return new BusinessException($"Kod nije ispravan. Preostalo pokušaja: {AppConstants.ResetKodMaxPokusaja - pokusaji}.",
            nameof(ResetPasswordRequest.Kod));
    }

    private static string TokenCacheKey(string jti) => $"opozvan-token:{jti}";

    private static string ResetPokusajiCacheKey(int korisnikId) => $"reset-pokusaji:{korisnikId}";
}
