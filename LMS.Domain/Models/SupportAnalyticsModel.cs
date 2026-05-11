using LMS.Domain.Enums;

namespace LMS.Domain.Models;

public class SupportAnalyticsModel
{
    public int TotalTickets { get; set; }
    public List<CategoryStat> CategoryBreakdown { get; set; } = [];
    public List<StatusStat> StatusBreakdown { get; set; } = [];
}

public class CategoryStat
{
    public SupportCategory Category { get; set; }
    public string Label { get; set; } = null!;
    public int Count { get; set; }
    public double Percentage { get; set; }
}

public class StatusStat
{
    public SupportTicketStatus Status { get; set; }
    public int Count { get; set; }
}
