using MediatR;

namespace Caas.Application.Features.Chat.MarkAsRead;

/// <summary>
/// Moves the caller's read cursor in a room up to <paramref name="UpToMessageId"/> (or to now when omitted).
/// The cursor never moves backward.
/// </summary>
/// <returns>False when the caller is not a member of the room or the message is not in it.</returns>
public sealed record MarkRoomAsReadCommand(Guid UserId, Guid ChatRoomId, Guid? UpToMessageId = null) : IRequest<bool>;
