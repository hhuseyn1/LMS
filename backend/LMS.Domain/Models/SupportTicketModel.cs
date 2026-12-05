using LMS.Domain.Enums;

namespace LMS.Domain.Models;

public class SupportTicketModel
{
    public Guid Id { get; set; }
    public Guid CreatorId { get; set; }
    public Roles CreatorRole { get; set; }
    public string CreatorName { get; set; } = null!;
    public string Title { get; set; } = null!;
    public SupportCategory Category { get; set; }
    public SupportTicketStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public int MessageCount { get; set; }
}
