namespace Caas.Domain.Entities;

/// <summary>A single-use refresh token. Only its hash is stored; the raw value is handed to the client once.</summary>
public class RefreshToken
{
    public const int TokenHashLength = 64;

    public Guid Id { get; set; }
    public required string TokenHash { get; set; }

    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid? ReplacedByTokenId { get; set; }

    public bool IsRevoked => RevokedAt is not null;

    public bool IsActive(DateTime now) => !IsRevoked && ExpiresAt > now;

    public void Revoke(DateTime now, Guid? replacedByTokenId = null)
    {
        RevokedAt = now;
        ReplacedByTokenId = replacedByTokenId;
    }
}
