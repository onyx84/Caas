using System.Text.Json;
using Caas.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Caas.Infrastructure.Messaging;

/// <summary>Pulls messages off the queue and dispatches each one to a scoped <see cref="IMessageHandler{TMessage}"/>.</summary>
public sealed class QueueProcessor<TMessage>(
    IQueueClient queueClient,
    IServiceScopeFactory scopeFactory,
    ILogger<QueueProcessor<TMessage>> logger) : BackgroundService
    where TMessage : class
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var queueMessage = await queueClient.DequeueAsync(stoppingToken);
                await ProcessAsync(queueMessage, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Queue processing for {MessageType} failed; retrying in {RetryDelay}.", typeof(TMessage).Name, RetryDelay);
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    internal async Task ProcessAsync(QueueMessage queueMessage, CancellationToken cancellationToken)
    {
        var message = Deserialize(queueMessage.Payload);
        if (message is null)
        {
            logger.LogWarning("Discarding malformed {MessageType} (delivery tag {DeliveryTag}).", typeof(TMessage).Name, queueMessage.DeliveryTag);
            await queueClient.RejectAsync(queueMessage.DeliveryTag, requeue: false, cancellationToken);
            return;
        }

        try
        {
            await HandleAsync(message, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Retry once; a message that fails again is dropped so it cannot block the queue.
            var requeue = !queueMessage.Redelivered;
            logger.LogError(ex, "Handling {MessageType} failed (delivery tag {DeliveryTag}, requeue: {Requeue}).",
                typeof(TMessage).Name, queueMessage.DeliveryTag, requeue);
            await queueClient.RejectAsync(queueMessage.DeliveryTag, requeue, cancellationToken);
            return;
        }

        await queueClient.AcknowledgeAsync(queueMessage.DeliveryTag, cancellationToken);
    }

    private async Task HandleAsync(TMessage message, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IMessageHandler<TMessage>>();
        await handler.HandleAsync(message, cancellationToken);
    }

    private static TMessage? Deserialize(string payload)
    {
        try
        {
            return JsonSerializer.Deserialize<TMessage>(payload, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
