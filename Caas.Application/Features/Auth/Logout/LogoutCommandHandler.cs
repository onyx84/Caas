using Caas.Abstractions.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Caas.Application.Features.Auth.Logout;

public sealed class LogoutCommandHandler(IApplicationDbContext dbContext, TimeProvider timeProvider)
    : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var tokenHash = RefreshTokenSecret.Hash(request.RefreshToken);
        var stored = await dbContext.RefreshTokens.SingleOrDefaultAsync(
            x => x.TokenHash == tokenHash && x.UserId == request.UserId && x.RevokedAt == null,
            cancellationToken);

        if (stored is null)
            return;

        stored.Revoke(timeProvider.GetUtcNow().UtcDateTime);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
