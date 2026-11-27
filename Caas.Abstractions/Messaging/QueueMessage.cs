namespace Caas.Abstractions.Messaging;

public sealed record QueueMessage(string Payload, ulong DeliveryTag, string RoutingKey, bool Redelivered);
