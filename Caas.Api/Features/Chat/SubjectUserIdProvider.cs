using Caas.Abstractions.Auth;
using Microsoft.AspNetCore.SignalR;

namespace Caas.Api.Features.Chat;

/// <summary>Identifies SignalR users by the JWT "sub" claim, so messages can be addressed to a user id.</summary>
public sealed class SubjectUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User?.FindFirst(CaasClaimTypes.UserId)?.Value;
}
