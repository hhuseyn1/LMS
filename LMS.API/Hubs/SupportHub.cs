using LMS.Application.Interfaces;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.IdentityModel.Tokens.Jwt;

namespace LMS.API.Hubs;

[Authorize(AuthenticationSchemes = "AuthScheme")]
public class SupportHub(ISupportService supportService, IAttemptTracker attemptTracker) : Hub
{
    private const int MaxMessagesPerWindow = 20;
    private static readonly TimeSpan MessageWindow = TimeSpan.FromSeconds(30);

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

        if (await attemptTracker.AddAsync($"chat:{userId}", 1, MessageWindow) > MaxMessagesPerWindow)
            throw new HubException("You are sending messages too quickly. Please wait a moment.");

        SupportMessageModel message;
        try
        {
            message = await supportService.SaveMessageAsync(ticketId, userId, content, isFromStaff);
        }
        catch (ParameterValidationException ex)
        {
            throw new HubException(ex.Message);
        }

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
