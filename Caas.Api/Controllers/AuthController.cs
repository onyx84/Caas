using System.ComponentModel.DataAnnotations;
using Caas.Api.Auth;
using Caas.Application.Features.Auth;
using Caas.Application.Features.Auth.GetCurrentUser;
using Caas.Application.Features.Auth.Login;
using Caas.Application.Features.Auth.Logout;
using Caas.Application.Features.Auth.Refresh;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Caas.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(ISender sender) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthTokens>> Login(LoginCommand command, CancellationToken cancellationToken) =>
        await sender.Send(command, cancellationToken) is { } tokens ? Ok(tokens) : Unauthorized();

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthTokens>> Refresh(RefreshTokenCommand command, CancellationToken cancellationToken) =>
        await sender.Send(command, cancellationToken) is { } tokens ? Ok(tokens) : Unauthorized();

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new LogoutCommand(User.GetAuthenticatedUser().UserId, request.RefreshToken), cancellationToken);
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken cancellationToken) =>
        await sender.Send(new GetCurrentUserQuery(User.GetAuthenticatedUser().UserId), cancellationToken) is { } currentUser
            ? Ok(currentUser)
            : NotFound();

    public sealed record LogoutRequest([Required] string RefreshToken);
}
