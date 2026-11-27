using Caas.Application.Features.Chat.SendMessage;
using MediatR;

namespace Caas.Application.Features.Chat.SendDirectMessage;

/// <summary>Sends a 1:1 message to a contact, creating their direct room on the first message.</summary>
public sealed record SendDirectMessageCommand(
    Guid SenderUserId,
    string SenderUserName,
    Guid SenderOrganizationId,
    Guid RecipientUserId,
    string? Content) : IRequest<SendChatMessageResult>;
