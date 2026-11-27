using Caas.Abstractions.Data;
using Caas.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Caas.Application.Features.Chat.GetConversations;

public sealed class GetConversationsQueryHandler(IApplicationDbContext dbContext, ChatAccessRules accessRules)
    : IRequestHandler<GetConversationsQuery, IReadOnlyList<ConversationDto>>
{
    private const int MinimumGroupMembers = 2;

    public async Task<IReadOnlyList<ConversationDto>> Handle(GetConversationsQuery request, CancellationToken cancellationToken)
    {
        var reachableContacts = await LoadReachableContactsAsync(request, cancellationToken);
        var reachableIds = reachableContacts.Select(contact => contact.UserId).ToHashSet();
        var rooms = await LoadRoomsAsync(request.UserId, cancellationToken);

        var roomConversations = rooms
            .Where(room => room.Type == ChatRoomType.Direct || room.OtherMembers.Count + 1 >= MinimumGroupMembers)
            .Select(room => ToConversation(room, reachableIds));

        var contactsWithRoom = rooms
            .Where(room => room.Type == ChatRoomType.Direct)
            .SelectMany(room => room.OtherMembers.Select(member => member.UserId))
            .ToHashSet();

        var newContacts = reachableContacts
            .Where(contact => !contactsWithRoom.Contains(contact.UserId))
            .Select(contact => new ConversationDto(null, ChatRoomType.Direct, null, [contact], 0, false, null));

        return roomConversations
            .Concat(newContacts)
            .OrderByDescending(conversation => conversation.LastMessageAt ?? DateTime.MinValue)
            .ThenBy(conversation => conversation.Name ?? conversation.Users.FirstOrDefault()?.Name)
            .ToList();
    }

    private Task<List<ConversationUserDto>> LoadReachableContactsAsync(GetConversationsQuery request, CancellationToken cancellationToken)
    {
        var reachableIds = accessRules.ReachableUserIds(request.UserId, request.OrganizationId);
        return dbContext.Users
            .Where(user => reachableIds.Contains(user.Id))
            .Select(user => new ConversationUserDto(user.Id, user.UserName!))
            .ToListAsync(cancellationToken);
    }

    private Task<List<RoomSummary>> LoadRoomsAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.ChatRoomMembers
            .Where(me => me.UserId == userId)
            .Select(me => new RoomSummary(
                me.ChatRoomId,
                me.ChatRoom.Type,
                me.ChatRoom.Name,
                me.ChatRoom.ArchivedAt != null,
                me.ChatRoom.Members
                    .Where(other => other.UserId != userId)
                    .Select(other => new ConversationUserDto(other.UserId, other.User.UserName!))
                    .ToList(),
                me.ChatRoom.Messages.Count(message =>
                    message.SenderUserId != userId && (me.LastReadAt == null || message.CreatedAt > me.LastReadAt)),
                me.ChatRoom.Messages.Max(message => (DateTime?)message.CreatedAt)))
            .ToListAsync(cancellationToken);

    private static ConversationDto ToConversation(RoomSummary room, IReadOnlySet<Guid> reachableIds)
    {
        var isDirect = room.Type == ChatRoomType.Direct;
        var contactLost = isDirect && room.OtherMembers.Any(member => !reachableIds.Contains(member.UserId));

        return new ConversationDto(
            room.RoomId,
            room.Type,
            isDirect ? null : room.Name,
            room.OtherMembers,
            room.UnreadMessageCount,
            room.IsArchived || contactLost,
            room.LastMessageAt);
    }

    private sealed record RoomSummary(
        Guid RoomId,
        ChatRoomType Type,
        string? Name,
        bool IsArchived,
        List<ConversationUserDto> OtherMembers,
        int UnreadMessageCount,
        DateTime? LastMessageAt);
}
