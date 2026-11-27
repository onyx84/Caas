using Caas.Abstractions.Data;
using Caas.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Caas.Application.Features.Auth.Login;

public sealed class LoginCommandHandler(
    UserManager<ApplicationUser> userManager,
    AuthTokenIssuer tokenIssuer,
    IApplicationDbContext dbContext) : IRequestHandler<LoginCommand, AuthTokens?>
{
    public async Task<AuthTokens?> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await FindUserAsync(request.UserName);
        if (user is null || !await TryAcceptPasswordAsync(user, request.Password))
            return null;

        var tokens = tokenIssuer.Issue(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return tokens;
    }

    private async Task<ApplicationUser?> FindUserAsync(string userNameOrEmail) =>
        await userManager.FindByNameAsync(userNameOrEmail) ?? await userManager.FindByEmailAsync(userNameOrEmail);

    /// <summary>Checks the password while enforcing lockout after repeated failures.</summary>
    private async Task<bool> TryAcceptPasswordAsync(ApplicationUser user, string password)
    {
        if (await userManager.IsLockedOutAsync(user))
            return false;

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user);
            return false;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return true;
    }
}
