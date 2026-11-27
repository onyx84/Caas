using Caas.Abstractions.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Caas.Application.Features.Auth.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler(IApplicationDbContext dbContext)
    : IRequestHandler<GetCurrentUserQuery, CurrentUserResponse?>
{
    public Task<CurrentUserResponse?> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken) =>
        dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == request.UserId)
            .Select(user => new CurrentUserResponse(
                user.Id,
                user.UserName!,
                user.Email,
                user.OrganizationId,
                user.Organization.Name))
            .SingleOrDefaultAsync(cancellationToken);
}
