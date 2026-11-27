using Caas.Abstractions.Chat;
using MediatR;

namespace Caas.Application.Features.Chat.GetRoomMessages;

/// <summary>
/// A page of a room's messages, oldest first. <paramref name="AfterMessageId"/> pages forward (offline sync);
/// otherwise the newest messages are returned, optionally before <paramref name="BeforeMessageId"/> (history).
/// </summary>
/// <returns>The messages, or null when the user is not a member of the room.</returns>
public sealed record GetRoomMessagesQuery(
    Guid UserId,
    Guid ChatRoomId,
    Guid? AfterMessageId = null,
    Guid? BeforeMessageId = null,
    int? Limit = null) : IRequest<IReadOnlyList<ChatMessageDto>?>
{
    public const int DefaultLimit = 50;
    public const int MaxLimit = 200;

    public int PageSize => Math.Clamp(Limit ?? DefaultLimit, 1, MaxLimit);
}
