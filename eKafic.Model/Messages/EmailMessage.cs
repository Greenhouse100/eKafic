namespace eKafic.Model.Messages;

/// <summary>
/// Poruka koju API šalje na RabbitMQ, a eKafic.Worker preuzima i šalje kao e-mail.
/// </summary>
public class EmailMessage
{
    public string To { get; set; } = string.Empty;
    public string ToName { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}
