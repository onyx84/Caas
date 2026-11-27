using MediatR;

namespace Caas.Application.Features.Auth.GetCurrentUser;

public sealed record GetCurrentUserQuery(Guid UserId) : IRequest<CurrentUserResponse?>;

public sealed record CurrentUserResponse(
    Guid Id,
    string UserName,
    string? Email,
    Guid OrganizationId,
    string OrganizationName);
