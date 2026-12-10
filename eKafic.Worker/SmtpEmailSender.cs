using System.Net;
using System.Net.Mail;
using eKafic.Model.Configuration;
using eKafic.Model.Messages;

namespace eKafic.Worker;

/// <summary>Šalje e-mail putem SMTP servera; postavke se čitaju iz .env jednom pri pokretanju.</summary>
public sealed class SmtpEmailSender
{
    private readonly string _host;
    private readonly int _port;
    private readonly string? _username;
    private readonly string? _password;
    private readonly bool _useSsl;
    private readonly string _from;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(ILogger<SmtpEmailSender> logger)
    {
        _logger = logger;
        _host = ConfigKeys.Required(ConfigKeys.SmtpHost);
        _port = int.Parse(ConfigKeys.Required(ConfigKeys.SmtpPort));
        _username = Environment.GetEnvironmentVariable(ConfigKeys.SmtpUser);
        _password = Environment.GetEnvironmentVariable(ConfigKeys.SmtpPassword);
        _useSsl = bool.TryParse(Environment.GetEnvironmentVariable(ConfigKeys.SmtpUseSsl), out var ssl) && ssl;
        _from = ConfigKeys.Required(ConfigKeys.SmtpFrom);
    }

    public async Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        using var mail = new MailMessage
        {
            From = new MailAddress(_from, "eKafić"),
            Subject = message.Subject,
            Body = message.Body,
            IsBodyHtml = false
        };
        mail.To.Add(new MailAddress(message.To, message.ToName));

        using var client = new SmtpClient(_host, _port) { EnableSsl = _useSsl };
        if (!string.IsNullOrWhiteSpace(_username))
        {
            client.Credentials = new NetworkCredential(_username, _password);
        }

        await client.SendMailAsync(mail, ct);
        _logger.LogInformation("E-mail poslan: {To} – {Subject}", message.To, message.Subject);
    }
}
