using System.ComponentModel.DataAnnotations;
using MediatR;

namespace Caas.Application.Features.Auth.Login;

/// <param name="UserName">The user name or email address.</param>
/// <returns>Tokens on success; null when the credentials are rejected.</returns>
public sealed record LoginCommand(
    [Required] string UserName,
    [Required] string Password) : IRequest<AuthTokens?>;
