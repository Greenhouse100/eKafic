using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using eKafic.Model.Constants;
using eKafic.Model.Exceptions;
using eKafic.Services.Interfaces;

namespace eKafic.API.Infrastructure;

/// <summary>Čita identitet korisnika isključivo iz validiranog JWT tokena (nikad iz rute ili body-ja).</summary>
public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUserService(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    private ClaimsPrincipal? User => _accessor.HttpContext?.User;

    public int KorisnikId
    {
        get
        {
            var value = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : throw new UnauthorizedAppException("Korisnik nije prijavljen.");
        }
    }

    public bool IsAdmin => User?.IsInRole(Roles.Admin) ?? false;

    public bool IsRadnik => User?.IsInRole(Roles.Radnik) ?? false;

    public bool IsKorisnik => User?.IsInRole(Roles.Korisnik) ?? false;

    public string TokenId => User?.FindFirstValue(JwtRegisteredClaimNames.Jti) ?? throw new UnauthorizedAppException("Token nije ispravan.");

    public DateTime TokenIstice => long.TryParse(User?.FindFirstValue(JwtRegisteredClaimNames.Exp), out var unix)
        ? DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime
        : throw new UnauthorizedAppException("Token nije ispravan.");
}
