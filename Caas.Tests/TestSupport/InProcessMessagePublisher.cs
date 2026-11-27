using Caas.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace Caas.Tests.TestSupport;

/// <summary>Stands in for the broker: hands each published message straight to its real handler.</summary>
internal sealed class InProcessMessagePublisher(IServiceScopeFactory scopeFactory) : IMessagePublisher
{
    public async Task PublishAsync<TMessage>(TMessage message, string routingKey, CancellationToken cancellationToken = default)
        where TMessage : class
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IMessageHandler<TMessage>>().HandleAsync(message, cancellationToken);
    }
}
