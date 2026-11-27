namespace Caas.Abstractions.Chat;

/// <summary>Pushes a stored message to its recipients' live connections, on any server instance.</summary>
public interface IChatBroadcaster
{
    Task BroadcastAsync(ChatMessageDto message, IReadOnlyCollection<Guid> recipientUserIds, CancellationToken cancellationToken);
}
