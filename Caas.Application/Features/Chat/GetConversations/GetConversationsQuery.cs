using Caas.Domain.Entities;
using MediatR;

namespace Caas.Application.Features.Chat.GetConversations;

/// <summary>
/// Everything the user can chat in: their group rooms (at least 2 members), their direct rooms, and reachable
/// contacts they have not messaged yet (<see cref="ConversationDto.RoomId"/> is null until the first message).
/// Most recent activity first.
/// </summary>
public sealed record GetConversationsQuery(Guid UserId, Guid OrganizationId) : IRequest<IReadOnlyList<ConversationDto>>;

/// <param name="RoomId">Null for a contact you have not messaged yet; send with SendDirectMessage to create it.</param>
/// <param name="Name">Group name; null for direct conversations.</param>
/// <param name="Users">The other participants (never includes the caller).</param>
/// <param name="IsArchived">Read-only: the room is archived, or a direct contact is no longer reachable.</param>
public sealed record ConversationDto(
    Guid? RoomId,
    ChatRoomType Type,
    string? Name,
    IReadOnlyList<ConversationUserDto> Users,
    int UnreadMessageCount,
    bool IsArchived,
    DateTime? LastMessageAt);

public sealed record ConversationUserDto(Guid UserId, string Name);
