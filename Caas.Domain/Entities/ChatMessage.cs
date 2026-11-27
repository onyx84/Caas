using Caas.Domain.Common;

namespace Caas.Domain.Entities;

public class ChatMessage : IAuditable, ISoftDeletable
{
    public const int MaxContentLength = 4000;

    public Guid Id { get; set; }
    public required string Content { get; set; }

    public Guid ChatRoomId { get; set; }
    public ChatRoom ChatRoom { get; set; } = null!;

    public Guid SenderUserId { get; set; }
    public ApplicationUser Sender { get; set; } = null!;

    public Guid SenderOrganizationId { get; set; }
    public Organization SenderOrganization { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
