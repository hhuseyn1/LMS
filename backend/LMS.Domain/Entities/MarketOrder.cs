using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class MarketOrder : BaseEntity
{
    public MarketOrder()
    {
        ItemName = null!;
    }

    public MarketOrder(Guid studentId, MarketItem item) : this()
    {
        StudentId = studentId;
        ItemId = item.Id;
        ItemName = item.Name;
        Price = item.Price;
        Status = MarketOrderStatus.Pending;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }

    public Guid StudentId { get; set; }
    public Student? Student { get; set; }

    public Guid ItemId { get; set; }
    public MarketItem? Item { get; set; }

    public string ItemName { get; set; }
    public int Price { get; set; }

    public MarketOrderStatus Status { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
