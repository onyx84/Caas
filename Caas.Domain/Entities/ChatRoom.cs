using Caas.Domain.Common;

namespace Caas.Domain.Entities;

public class ChatRoom : IAuditable, ISoftDeletable, IArchivable
{
    public const int MaxNameLength = 200;
    public const int DirectKeyLength = 73; // two 36-character guids and a separator

    public Guid Id { get; set; }
    public ChatRoomType Type { get; set; }

    /// <summary>Display name of a group room; direct rooms have none.</summary>
    public string? Name { get; set; }

    /// <summary>Identifies the pair of a direct room so each pair has at most one; null for groups.</summary>
    public string? DirectKey { get; set; }

    public ICollection<ChatRoomOrganization> Organizations { get; set; } = [];
    public ICollection<ChatRoomMember> Members { get; set; } = [];
    public ICollection<ChatMessage> Messages { get; set; } = [];

    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public DateTime? ArchivedAt { get; set; }
    public Guid? ArchivedBy { get; set; }

    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    /// <summary>The same key for (a, b) and (b, a).</summary>
    public static string DirectKeyFor(Guid userA, Guid userB)
    {
        var (first, second) = string.CompareOrdinal(userA.ToString(), userB.ToString()) <= 0 ? (userA, userB) : (userB, userA);
        return $"{first}:{second}";
    }

    public static ChatRoom CreateDirect(Guid userA, Guid userB) => new()
    {
        Id = Guid.CreateVersion7(),
        Type = ChatRoomType.Direct,
        DirectKey = DirectKeyFor(userA, userB),
        CreatedBy = userA,
        Members = [new ChatRoomMember { UserId = userA }, new ChatRoomMember { UserId = userB }]
    };
}
