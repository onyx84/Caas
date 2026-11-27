using Caas.Abstractions.Data;
using Caas.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Caas.Application.Features.Auth.Refresh;

public sealed class RefreshTokenCommandHandler(
    IApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    AuthTokenIssuer tokenIssuer,
    TimeProvider timeProvider,
    ILogger<RefreshTokenCommandHandler> logger) : IRequestHandler<RefreshTokenCommand, AuthTokens?>
{
    public async Task<AuthTokens?> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var tokenHash = RefreshTokenSecret.Hash(request.RefreshToken);
        var stored = await dbContext.RefreshTokens
            .Include(x => x.User)
            .SingleOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

        if (stored is null)
            return null;

        if (stored.IsRevoked)
        {
            await RevokeAllForUserAsync(stored.UserId, now, cancellationToken);
            return null;
        }

        if (!stored.IsActive(now) || await userManager.IsLockedOutAsync(stored.User))
            return null;

        var tokens = tokenIssuer.Rotate(stored);
        await dbContext.SaveChangesAsync(cancellationToken);
        return tokens;
    }

    /// <summary>A revoked token being replayed suggests it was stolen, so every session of that user is ended.</summary>
    private async Task RevokeAllForUserAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        logger.LogWarning("Revoked refresh token reused for user {UserId}; revoking all of the user's refresh tokens.", userId);

        var activeTokens = await dbContext.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
            token.Revoke(now);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
