using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Caas.Infrastructure.Messaging;

/// <summary>Owns the single, auto-recovering broker connection and hands out channels with the topology declared.</summary>
public sealed class RabbitMqConnection(IOptions<RabbitMqOptions> options) : IAsyncDisposable
{
    private readonly RabbitMqOptions _options = options.Value;
    private readonly SemaphoreSlim _connectLock = new(1, 1);
    private IConnection? _connection;

    public async Task<IChannel> CreateChannelAsync(bool publisherConfirms, CancellationToken cancellationToken)
    {
        var connection = await GetConnectionAsync(cancellationToken);
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: publisherConfirms,
            publisherConfirmationTrackingEnabled: publisherConfirms);

        var channel = await connection.CreateChannelAsync(channelOptions, cancellationToken);
        await DeclareTopologyAsync(channel, cancellationToken);
        return channel;
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is not null) return _connection;

        await _connectLock.WaitAsync(cancellationToken);
        try
        {
            return _connection ??= await CreateConnectionFactory().CreateConnectionAsync(cancellationToken);
        }
        finally
        {
            _connectLock.Release();
        }
    }

    private ConnectionFactory CreateConnectionFactory() => new()
    {
        HostName = _options.HostName,
        Port = _options.Port,
        UserName = _options.UserName,
        Password = _options.Password,
        ClientProvidedName = "caas-api"
    };

    private async Task DeclareTopologyAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(_options.ExchangeName, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(_options.QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(_options.QueueName, _options.ExchangeName, _options.BindingKey, cancellationToken: cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();

        _connectLock.Dispose();
    }
}
