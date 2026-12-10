using eKafic.Model.Requests;
using eKafic.Model.Responses;

namespace eKafic.Services.Interfaces;

public interface IAuthService
{
    Task<KorisnikResponse> ProvjeriPristupneAsync(LoginRequest request, CancellationToken ct = default);
    Task<KorisnikResponse> RegistrujAsync(RegisterRequest request, CancellationToken ct = default);

    /// <summary>Odjava: token trenutnog zahtjeva se poništava na serveru.</summary>
    Task OdjaviAsync(CancellationToken ct = default);

    Task<bool> JeTokenOpozvanAsync(string jti, CancellationToken ct = default);
    Task ZatraziResetLozinkeAsync(ForgotPasswordRequest request, CancellationToken ct = default);
    Task ResetujLozinkuAsync(ResetPasswordRequest request, CancellationToken ct = default);
}
