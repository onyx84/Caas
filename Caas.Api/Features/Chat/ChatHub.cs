using Caas.Abstractions.Chat;
using Caas.Api.Auth;
using Caas.Application.Features.Chat.GetRoomMessages;
using Caas.Application.Features.Chat.MarkAsRead;
using Caas.Application.Features.Chat.SendDirectMessage;
using Caas.Application.Features.Chat.SendMessage;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Caas.Api.Features.Chat;

/// <summary>
/// Real-time chat transport. Every message in a room the caller belongs to arrives as
/// <see cref="IChatClient.MessageReceived"/> (addressed to the user, so rooms created later reach them too).
/// After connecting, a client fetches its rooms from GET /api/conversations and calls <see cref="SyncMessages"/>
/// per room to catch up on anything sent while it was offline.
/// </summary>
[Authorize]
public sealed class ChatHub(ISender sender) : Hub<IChatClient>
{
    public const string Path = "/hubs/chat";

    public Task<SendChatMessageResult> SendMessage(Guid chatRoomId, string? content)
    {
        var user = CurrentUser;
        return sender.Send(
            new SendChatMessageCommand(user.UserId, user.UserName, user.OrganizationId, chatRoomId, content),
            Context.ConnectionAborted);
    }

    /// <summary>Messages a contact; the first message creates your direct room and the result carries its id.</summary>
    public Task<SendChatMessageResult> SendDirectMessage(Guid recipientUserId, string? content)
    {
        var user = CurrentUser;
        return sender.Send(
            new SendDirectMessageCommand(user.UserId, user.UserName, user.OrganizationId, recipientUserId, content),
            Context.ConnectionAborted);
    }

    /// <summary>Marks the room read up to the given message (or everything, when null).</summary>
    public async Task MarkAsRead(Guid chatRoomId, Guid? upToMessageId)
    {
        if (!await sender.Send(new MarkRoomAsReadCommand(CurrentUser.UserId, chatRoomId, upToMessageId), Context.ConnectionAborted))
            throw new HubException("Chat room or message not found.");
    }

    public async Task<IReadOnlyList<ChatMessageDto>> SyncMessages(Guid chatRoomId, Guid? afterMessageId) =>
        await sender.Send(new GetRoomMessagesQuery(CurrentUser.UserId, chatRoomId, afterMessageId), Context.ConnectionAborted)
        ?? throw new HubException("Chat room not found.");

    // [Authorize] applies the identity policy at connect time, so the identity is always present here.
    private AuthenticatedUser CurrentUser => Context.User!.GetAuthenticatedUser();
}
