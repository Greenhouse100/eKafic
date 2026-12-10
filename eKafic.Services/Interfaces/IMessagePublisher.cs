using eKafic.Model.Messages;

namespace eKafic.Services.Interfaces;

/// <summary>Slanje poruka na RabbitMQ (implementacija u API projektu).</summary>
public interface IMessagePublisher
{
    Task PublishEmailAsync(EmailMessage message, CancellationToken ct = default);
}
