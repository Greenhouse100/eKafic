using eKafic.API.Infrastructure;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

/// <summary>
/// Prijava, registracija i reset lozinke su jedini anonimni endpointi: korisnik koji je zaboravio
/// lozinku ne može se prijaviti, pa zahtjev za kod i reset lozinke moraju biti dostupni bez tokena.
/// </summary>
[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly IAuthService _authService;
    private readonly JwtTokenService _tokenService;

    public AuthController(IAuthService authService, JwtTokenService tokenService)
    {
        _authService = authService;
        _tokenService = tokenService;
    }

    /// <summary>Prijava; kredencijali se šalju isključivo u body-ju POST zahtjeva.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<LoginResponse> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        _tokenService.Kreiraj(await _authService.ProvjeriPristupneAsync(request, ct));

    /// <summary>Registracija novog korisnika (uvijek s ulogom "Korisnik").</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<LoginResponse> Register([FromBody] RegisterRequest request, CancellationToken ct) =>
        _tokenService.Kreiraj(await _authService.RegistrujAsync(request, ct));

    /// <summary>Odjava: token se poništava na serveru (dodaje se u listu opozvanih tokena).</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await _authService.OdjaviAsync(ct);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<PorukaResponse> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        await _authService.ZatraziResetLozinkeAsync(request, ct);
        return new PorukaResponse { Message = "Ako nalog s ovom e-mail adresom postoji, poslali smo kod za reset lozinke." };
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<PorukaResponse> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        await _authService.ResetujLozinkuAsync(request, ct);
        return new PorukaResponse { Message = "Lozinka je uspješno promijenjena. Sada se možete prijaviti." };
    }
}
