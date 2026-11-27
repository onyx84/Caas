namespace Caas.Abstractions.Chat;

/// <summary>A chat message as delivered to clients, both live and through sync/history.</summary>
public sealed record ChatMessageDto(
    Guid MessageId,
    Guid ChatRoomId,
    Guid SenderUserId,
    string SenderUserName,
    Guid SenderOrganizationId,
    string Content,
    DateTime SentAt);
