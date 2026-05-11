using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class SupportTicket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CreatorId { get; set; }
    public Roles CreatorRole { get; set; }
    public string CreatorName { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string InitialMessage { get; set; } = null!;
    public SupportCategory Category { get; set; } = SupportCategory.Other;
    public SupportTicketStatus Status { get; set; } = SupportTicketStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }

    public ICollection<SupportMessage> Messages { get; set; } = [];
}
