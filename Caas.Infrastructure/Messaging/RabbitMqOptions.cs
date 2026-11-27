namespace Caas.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";

    public string ExchangeName { get; set; } = "caas.chat";
    public string QueueName { get; set; } = "caas.chat.messages";
    public string BindingKey { get; set; } = "chat.#";
    public ushort PrefetchCount { get; set; } = 10;
}
