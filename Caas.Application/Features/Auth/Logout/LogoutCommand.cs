using MediatR;

namespace Caas.Application.Features.Auth.Logout;

/// <summary>Revokes the caller's refresh token. Idempotent: unknown or already revoked tokens are ignored.</summary>
public sealed record LogoutCommand(Guid UserId, string RefreshToken) : IRequest;
