using System.ComponentModel.DataAnnotations;
using MediatR;

namespace Caas.Application.Features.Auth.Refresh;

/// <returns>A new token pair; null when the refresh token is unknown, expired, or revoked.</returns>
public sealed record RefreshTokenCommand([Required] string RefreshToken) : IRequest<AuthTokens?>;
