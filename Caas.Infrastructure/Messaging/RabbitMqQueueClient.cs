using System.Text;
using System.Threading.Channels;
using Caas.Abstractions.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Caas.Infrastructure.Messaging;

/// <summary>Bridges RabbitMQ push deliveries to a pull-based <see cref="IQueueClient"/>. Buffer size is bounded by the prefetch count.</summary>
public sealed class RabbitMqQueueClient(
    RabbitMqConnection connection,
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqQueueClient> logger) : IQueueClient, IAsyncDisposable
{
    private readonly RabbitMqOptions _options = options.Value;
    private readonly Channel<QueueMessage> _deliveries = Channel.CreateUnbounded<QueueMessage>();
    private readonly SemaphoreSlim _startLock = new(1, 1);
    private IChannel? _channel;

    public async Task<QueueMessage> DequeueAsync(CancellationToken cancellationToken)
    {
        await EnsureConsumingAsync(cancellationToken);
        return await _deliveries.Reader.ReadAsync(cancellationToken);
    }

    public Task AcknowledgeAsync(ulong deliveryTag, CancellationToken cancellationToken = default) =>
        ConsumingChannel.BasicAckAsync(deliveryTag, multiple: false, cancellationToken).AsTask();

    public Task RejectAsync(ulong deliveryTag, bool requeue, CancellationToken cancellationToken = default) =>
        ConsumingChannel.BasicNackAsync(deliveryTag, multiple: false, requeue, cancellationToken).AsTask();

    private IChannel ConsumingChannel =>
        _channel ?? throw new InvalidOperationException("Cannot settle a message before consuming has started.");

    private async Task EnsureConsumingAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null) return;

        await _startLock.WaitAsync(cancellationToken);
        try
        {
            if (_channel is not null) return;

            var channel = await connection.CreateChannelAsync(publisherConfirms: false, cancellationToken);
            await channel.BasicQosAsync(prefetchSize: 0, _options.PrefetchCount, global: false, cancellationToken);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += BufferDeliveryAsync;
            await channel.BasicConsumeAsync(_options.QueueName, autoAck: false, consumer, cancellationToken);

            _channel = channel;
            logger.LogInformation("Consuming from queue {QueueName}.", _options.QueueName);
        }
        finally
        {
            _startLock.Release();
        }
    }

    private async Task BufferDeliveryAsync(object sender, BasicDeliverEventArgs delivery)
    {
        var message = new QueueMessage(
            Encoding.UTF8.GetString(delivery.Body.Span),
            delivery.DeliveryTag,
            delivery.RoutingKey,
            delivery.Redelivered);

        await _deliveries.Writer.WriteAsync(message, delivery.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        _deliveries.Writer.TryComplete();

        if (_channel is not null)
            await _channel.DisposeAsync();

        _startLock.Dispose();
    }
}
