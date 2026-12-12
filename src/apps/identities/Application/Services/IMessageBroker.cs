using Genocs.Common.CQRS.Events;

namespace Genocs.Identities.Application.Services;

public interface IMessageBroker
{
    Task PublishAsync(CancellationToken cancellationToken = default, params IEvent[] events);
}