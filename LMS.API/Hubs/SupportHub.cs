using LMS.Application.Interfaces;
using LMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.IdentityModel.Tokens.Jwt;

namespace LMS.API.Hubs;

[Authorize(AuthenticationSchemes = "AuthScheme")]
public class SupportHub(ISupportService supportService) : Hub
{
    public async Task JoinTicket(Guid ticketId)
    {
        await EnsureTicketAccessAsync(ticketId);

        await Groups.AddToGroupAsync(Context.ConnectionId, ticketId.ToString());
    }

    public async Task SendMessage(Guid ticketId, string content)
    {
        await EnsureTicketAccessAsync(ticketId);

        var userId = GetUserId();
        var role = GetUserRole();
        var isFromStaff = role is Roles.Admin or Roles.Manager;

        var message = await supportService.SaveMessageAsync(ticketId, userId, content, isFromStaff);

        await Clients.Group(ticketId.ToString()).SendAsync("ReceiveMessage", message);
    }

    private async Task EnsureTicketAccessAsync(Guid ticketId)
    {
        if (!await supportService.CanAccessTicketAsync(ticketId, GetUserId(), GetUserRole()))
            throw new HubException("Unauthorized");
    }

    private Guid GetUserId()
    {
        var value = Context.User?.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(value, out var id) ? id : throw new HubException("Unauthorized");
    }

    private Roles GetUserRole()
    {
        var value = Context.User?.Claims.FirstOrDefault(c => c.Type == "role")?.Value;
        return Enum.TryParse(value, out Roles role) ? role : throw new HubException("Unauthorized");
    }
}
