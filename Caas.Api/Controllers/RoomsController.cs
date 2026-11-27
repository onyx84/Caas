using Caas.Abstractions.Chat;
using Caas.Api.Auth;
using Caas.Application.Features.Chat.GetRoomMessages;
using Caas.Application.Features.Chat.MarkAsRead;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Caas.Api.Controllers;

// Non-members get 404 rather than 403 so they cannot probe which rooms exist in other organizations.
[ApiController]
[Route("api/rooms/{roomId:guid}")]
public sealed class RoomsController(ISender sender) : ControllerBase
{
    /// <summary>Message history (<paramref name="before"/>) or catch-up (<paramref name="after"/>), oldest first.</summary>
    [HttpGet("messages")]
    public async Task<ActionResult<IReadOnlyList<ChatMessageDto>>> GetMessages(
        Guid roomId,
        [FromQuery] Guid? after,
        [FromQuery] Guid? before,
        [FromQuery] int? limit,
        CancellationToken cancellationToken)
    {
        var query = new GetRoomMessagesQuery(User.GetAuthenticatedUser().UserId, roomId, after, before, limit);
        return await sender.Send(query, cancellationToken) is { } messages ? Ok(messages) : NotFound();
    }

    /// <summary>Marks the room read up to <c>messageId</c>, or entirely when the body is empty.</summary>
    [HttpPost("read")]
    public async Task<IActionResult> MarkAsRead(
        Guid roomId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MarkAsReadRequest? request,
        CancellationToken cancellationToken)
    {
        var command = new MarkRoomAsReadCommand(User.GetAuthenticatedUser().UserId, roomId, request?.MessageId);
        return await sender.Send(command, cancellationToken) ? NoContent() : NotFound();
    }

    public sealed record MarkAsReadRequest(Guid? MessageId);
}
