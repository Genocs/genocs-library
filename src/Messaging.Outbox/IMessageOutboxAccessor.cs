using Genocs.Messaging.Outbox.Messages;

namespace Genocs.Messaging.Outbox;

public interface IMessageOutboxAccessor
{
    Task<IReadOnlyList<OutboxMessage>> GetUnsentAsync(CancellationToken cancellationToken = default);
    Task ProcessAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task ProcessAsync(IEnumerable<OutboxMessage> outboxMessages, CancellationToken cancellationToken = default);
}