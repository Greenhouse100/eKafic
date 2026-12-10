namespace eKafic.Model.Configuration;

/// <summary>Nazivi konfiguracijskih ključeva (vrijednosti dolaze iz .env datoteke).</summary>
public static class ConfigKeys
{
    public const string DbServer = "DB_SERVER";
    public const string DbName = "DB_NAME";
    public const string DbUser = "DB_USER";
    public const string DbPassword = "SA_PASSWORD";

    public const string JwtKey = "JWT_KEY";
    public const string JwtIssuer = "JWT_ISSUER";
    public const string JwtTrajanjeSati = "JWT_TRAJANJE_SATI";

    public const string RabbitHost = "RABBITMQ_HOST";
    public const string RabbitPort = "RABBITMQ_PORT";
    public const string RabbitUser = "RABBITMQ_USER";
    public const string RabbitPassword = "RABBITMQ_PASSWORD";

    public const string SmtpHost = "SMTP_HOST";
    public const string SmtpPort = "SMTP_PORT";
    public const string SmtpUser = "SMTP_USERNAME";
    public const string SmtpPassword = "SMTP_PASSWORD";
    public const string SmtpUseSsl = "SMTP_USE_SSL";
    public const string SmtpFrom = "SMTP_FROM";

    public const string CorsOrigins = "CORS_ORIGINS";

    public static string Required(string key)
    {
        var value = Environment.GetEnvironmentVariable(key);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"Nedostaje konfiguracijska vrijednost '{key}' u .env datoteci.");
        }
        return value;
    }

    public static string BuildConnectionString() =>
        $"Server={Required(DbServer)};Database={Required(DbName)};User Id={Required(DbUser)};" +
        $"Password={Required(DbPassword)};TrustServerCertificate=True";
}
