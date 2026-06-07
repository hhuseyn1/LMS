using LMS.Application.Models.Requests;
using LMS.Domain.Enums;
using LMS.Domain.Models;

namespace LMS.Application.Interfaces;

public interface ISupportService
{
    Task<Guid> CreateTicketAsync(Guid creatorId, Roles creatorRole, CreateSupportTicketRequest request);
    Task<Page<SupportTicketModel>> GetTicketsAsync(Guid userId, Roles role, int skip = 0, int take = 20, SupportTicketStatus? status = null);
    Task<SupportTicketDetailModel> GetTicketDetailAsync(Guid ticketId, Guid userId, Roles role);
    Task<bool> CanAccessTicketAsync(Guid ticketId, Guid userId, Roles role);
    Task<SupportMessageModel> SaveMessageAsync(Guid ticketId, Guid senderId, string content, bool isFromStaff);
    Task UpdateStatusAsync(Guid ticketId, SupportTicketStatus status);
    Task CloseOwnTicketAsync(Guid ticketId, Guid userId);
    Task<SupportAnalyticsModel> GetAnalyticsAsync();
}
