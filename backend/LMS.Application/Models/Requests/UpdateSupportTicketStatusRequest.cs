using LMS.Domain.Enums;

namespace LMS.Application.Models.Requests;

public class UpdateSupportTicketStatusRequest
{
    public SupportTicketStatus Status { get; set; }
}
