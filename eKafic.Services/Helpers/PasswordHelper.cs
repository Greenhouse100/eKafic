using System.Security.Cryptography;

namespace eKafic.Services.Helpers;

public static class PasswordHelper
{
    private const int Iterations = 100_000;
    private const int KeySize = 32;
    private const int SaltSize = 16;

    public static string GenerateSalt() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(SaltSize));

    /// <summary>PBKDF2-SHA256; isti format koristi i runtime seeder i registracija.</summary>
    public static string Hash(string password, string salt)
    {
        var bytes = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(salt), Iterations, HashAlgorithmName.SHA256, KeySize);
        return Convert.ToBase64String(bytes);
    }

    public static bool Verify(string password, string salt, string hash)
    {
        var computed = Convert.FromBase64String(Hash(password, salt));
        return CryptographicOperations.FixedTimeEquals(computed, Convert.FromBase64String(hash));
    }
}
