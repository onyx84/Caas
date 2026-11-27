namespace Caas.Domain.Entities;

public class ChatRoomMember
{
    public Guid ChatRoomId { get; set; }
    public ChatRoom ChatRoom { get; set; } = null!;

    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public DateTime JoinedAt { get; set; }

    /// <summary>Read cursor: messages from others sent after this are unread.</summary>
    public DateTime? LastReadAt { get; set; }

    /// <summary>Moves the read cursor forward; never backward, so out-of-order calls are harmless.</summary>
    public void MarkReadUpTo(DateTime readAt)
    {
        if (LastReadAt is null || readAt > LastReadAt)
            LastReadAt = readAt;
    }
}
