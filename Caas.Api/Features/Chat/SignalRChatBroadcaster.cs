using Caas.Abstractions.Chat;
using Microsoft.AspNetCore.SignalR;

namespace Caas.Api.Features.Chat;

/// <summary>
/// Delivers to every connection of each recipient (see <see cref="SubjectUserIdProvider"/>);
/// with the Redis backplane this reaches connections on every server instance.
/// </summary>
public sealed class SignalRChatBroadcaster(IHubContext<ChatHub, IChatClient> hubContext) : IChatBroadcaster
{
    public Task BroadcastAsync(ChatMessageDto message, IReadOnlyCollection<Guid> recipientUserIds, CancellationToken cancellationToken) =>
        hubContext.Clients.Users(recipientUserIds.Select(id => id.ToString())).MessageReceived(message);
}
