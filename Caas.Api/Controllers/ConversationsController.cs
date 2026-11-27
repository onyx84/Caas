using Caas.Api.Auth;
using Caas.Application.Features.Chat.GetConversations;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Caas.Api.Controllers;

[ApiController]
[Route("api/conversations")]
public sealed class ConversationsController(ISender sender) : ControllerBase
{
    /// <summary>The caller's contacts and rooms, with unread counts, most recent activity first.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ConversationDto>>> GetConversations(CancellationToken cancellationToken)
    {
        var user = User.GetAuthenticatedUser();
        return Ok(await sender.Send(new GetConversationsQuery(user.UserId, user.OrganizationId), cancellationToken));
    }
}
