using eKafic.Model.Messages;
using eKafic.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace eKafic.Services.Helpers;

public static class MessagePublisherExtensions
{
    /// <summary>
    /// Predaje e-mail poruku za slanje na RabbitMQ; greška se logira, ali ne poništava već završenu operaciju.
    /// </summary>
    public static async Task PublishEmailSafeAsync(this IMessagePublisher publisher, ILogger logger, EmailMessage message, CancellationToken ct = default)
    {
        try
        {
            await publisher.PublishEmailAsync(message, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Slanje e-mail poruke na RabbitMQ nije uspjelo (primalac: {To}, naslov: {Subject}).", message.To, message.Subject);
        }
    }
}
