namespace Caas.Abstractions.Messaging;

public interface IQueueClient
{
    Task<QueueMessage> DequeueAsync(CancellationToken cancellationToken);
    Task AcknowledgeAsync(ulong deliveryTag, CancellationToken cancellationToken = default);
    Task RejectAsync(ulong deliveryTag, bool requeue, CancellationToken cancellationToken = default);
}
