using LMS.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;
using System.IdentityModel.Tokens.Jwt;

namespace LMS.API.Hubs;

/// <summary>
/// The token and session are checked when a connection opens. This checks the session again on every hub call,
/// so signing out, freezing, disabling or deleting an account also ends its open connections.
/// </summary>
public class SessionHubFilter(ISessionValidator sessions) : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var sid = invocationContext.Context.User?.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;

        if (!Guid.TryParse(sid, out var sessionId) || !await sessions.IsActiveAsync(sessionId))
        {
            invocationContext.Context.Abort();
            throw new HubException("Your session has ended. Please sign in again.");
        }

        return await next(invocationContext);
    }
}
