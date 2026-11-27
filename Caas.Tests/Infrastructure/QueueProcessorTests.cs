using Caas.Abstractions.Messaging;
using Caas.Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Caas.Tests.Infrastructure;

public class QueueProcessorTests
{
    private const ulong DeliveryTag = 42;

    private readonly IQueueClient _queueClient = Substitute.For<IQueueClient>();
    private readonly IMessageHandler<SampleMessage> _handler = Substitute.For<IMessageHandler<SampleMessage>>();
    private readonly QueueProcessor<SampleMessage> _processor;

    public QueueProcessorTests()
    {
        var scopeFactory = new ServiceCollection()
            .AddScoped(_ => _handler)
            .BuildServiceProvider()
            .GetRequiredService<IServiceScopeFactory>();

        _processor = new QueueProcessor<SampleMessage>(_queueClient, scopeFactory, NullLogger<QueueProcessor<SampleMessage>>.Instance);
    }

    [Fact]
    public async Task Acknowledges_after_the_handler_succeeds()
    {
        await _processor.ProcessAsync(Delivery("""{ "text": "hi" }"""), CancellationToken.None);

        await _handler.Received(1).HandleAsync(new SampleMessage("hi"), Arg.Any<CancellationToken>());
        await _queueClient.Received(1).AcknowledgeAsync(DeliveryTag, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Discards_malformed_payload_without_requeue()
    {
        await _processor.ProcessAsync(Delivery("{ broken"), CancellationToken.None);

        await _handler.DidNotReceiveWithAnyArgs().HandleAsync(default!, default);
        await _queueClient.Received(1).RejectAsync(DeliveryTag, false, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Requeues_a_failed_message_only_on_first_delivery(bool redelivered, bool expectedRequeue)
    {
        _handler.HandleAsync(default!, default).ThrowsAsyncForAnyArgs(new InvalidOperationException("boom"));

        await _processor.ProcessAsync(Delivery("""{ "text": "hi" }""", redelivered), CancellationToken.None);

        await _queueClient.Received(1).RejectAsync(DeliveryTag, expectedRequeue, Arg.Any<CancellationToken>());
        await _queueClient.DidNotReceiveWithAnyArgs().AcknowledgeAsync(default, default);
    }

    private static QueueMessage Delivery(string payload, bool redelivered = false) =>
        new(payload, DeliveryTag, "sample.key", redelivered);

    public sealed record SampleMessage(string Text);
}
