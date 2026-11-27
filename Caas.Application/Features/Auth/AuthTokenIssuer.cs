using Caas.Abstractions.Auth;
using Caas.Abstractions.Data;
using Caas.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Caas.Application.Features.Auth;

/// <summary>Issues access/refresh token pairs. New refresh tokens are tracked on the context; callers save changes.</summary>
public sealed class AuthTokenIssuer(
    IApplicationDbContext dbContext,
    IAccessTokenGenerator accessTokenGenerator,
    IOptions<JwtOptions> options,
    TimeProvider timeProvider)
{
    public AuthTokens Issue(ApplicationUser user) => Create(user).Tokens;

    /// <summary>Revokes <paramref name="current"/> and issues its single replacement.</summary>
    public AuthTokens Rotate(RefreshToken current)
    {
        var (tokens, replacement) = Create(current.User);
        current.Revoke(Now, replacement.Id);
        return tokens;
    }

    private (AuthTokens Tokens, RefreshToken Stored) Create(ApplicationUser user)
    {
        var accessToken = accessTokenGenerator.Generate(user);
        var rawRefreshToken = RefreshTokenSecret.Generate();

        var stored = new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TokenHash = RefreshTokenSecret.Hash(rawRefreshToken),
            CreatedAt = Now,
            ExpiresAt = Now.Add(options.Value.RefreshTokenLifetime)
        };
        dbContext.RefreshTokens.Add(stored);

        var tokens = new AuthTokens(accessToken.Value, accessToken.ExpiresAt, rawRefreshToken, stored.ExpiresAt);
        return (tokens, stored);
    }

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;
}
