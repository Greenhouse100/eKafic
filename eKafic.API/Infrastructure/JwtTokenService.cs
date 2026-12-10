using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using eKafic.Model.Configuration;
using eKafic.Model.Responses;
using Microsoft.IdentityModel.Tokens;

namespace eKafic.API.Infrastructure;

public class JwtSettings
{
    public string Key { get; init; } = string.Empty;
    public string Issuer { get; init; } = string.Empty;
    public int TrajanjeSati { get; init; }

    /// <summary>Čita JWT postavke iz environment varijabli (.env) jednom pri pokretanju.</summary>
    public static JwtSettings FromEnvironment()
    {
        var settings = new JwtSettings
        {
            Key = ConfigKeys.Required(ConfigKeys.JwtKey),
            Issuer = ConfigKeys.Required(ConfigKeys.JwtIssuer),
            TrajanjeSati = int.TryParse(ConfigKeys.Required(ConfigKeys.JwtTrajanjeSati), out var sati) && sati > 0
                ? sati
                : throw new InvalidOperationException($"{ConfigKeys.JwtTrajanjeSati} mora biti pozitivan cijeli broj (broj sati).")
        };

        if (Encoding.UTF8.GetByteCount(settings.Key) < 32)
        {
            throw new InvalidOperationException($"{ConfigKeys.JwtKey} mora imati najmanje 32 znaka.");
        }

        return settings;
    }

    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Key));
}

public class JwtTokenService
{
    private readonly JwtSettings _settings;

    public JwtTokenService(JwtSettings settings)
    {
        _settings = settings;
    }

    public LoginResponse Kreiraj(KorisnikResponse korisnik)
    {
        var istice = DateTime.UtcNow.AddHours(_settings.TrajanjeSati);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, korisnik.Id.ToString()),
            new(ClaimTypes.Name, korisnik.KorisnickoIme),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        claims.AddRange(korisnik.Uloge.Select(u => new Claim(ClaimTypes.Role, u)));

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Issuer,
            claims: claims,
            expires: istice,
            signingCredentials: new SigningCredentials(_settings.SigningKey, SecurityAlgorithms.HmacSha256));

        return new LoginResponse
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Istice = istice,
            Korisnik = korisnik
        };
    }
}
