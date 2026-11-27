namespace Caas.Domain.Entities;

/// <summary>An organization participating in a chat room; its users may become members.</summary>
public class ChatRoomOrganization
{
    public Guid ChatRoomId { get; set; }
    public ChatRoom ChatRoom { get; set; } = null!;

    public Guid OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;

    public DateTime JoinedAt { get; set; }
}
