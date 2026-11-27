using System.Text.Json;
using Caas.Abstractions.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Caas.Infrastructure.Messaging;

public sealed class RabbitMqMessagePublisher(RabbitMqConnection connection, IOptions<RabbitMqOptions> options)
    : IMessagePublisher, IAsyncDisposable
{
    private readonly string _exchangeName = options.Value.ExchangeName;
    private readonly SemaphoreSlim _channelLock = new(1, 1);
    private IChannel? _channel;

    public async Task PublishAsync<TMessage>(TMessage message, string routingKey, CancellationToken cancellationToken = default)
        where TMessage : class
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(message, JsonSerializerOptions.Web);
        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            Type = typeof(TMessage).Name
        };

        // A channel must not be used for concurrent publishes.
        await _channelLock.WaitAsync(cancellationToken);
        try
        {
            _channel ??= await connection.CreateChannelAsync(publisherConfirms: true, cancellationToken);
            await _channel.BasicPublishAsync(_exchangeName, routingKey, mandatory: false, properties, body, cancellationToken);
        }
        finally
        {
            _channelLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
            await _channel.DisposeAsync();

        _channelLock.Dispose();
    }
}
