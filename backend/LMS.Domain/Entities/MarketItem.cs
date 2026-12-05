namespace LMS.Domain.Entities;

public class MarketItem : BaseEntity
{
    public MarketItem()
    {
        Name = null!;
        Orders = [];
    }

    public MarketItem(string name, string? description, string? imageUrl, int price, int? stock, bool isActive) : this()
    {
        Name = name;
        Description = description;
        ImageUrl = imageUrl;
        Price = price;
        Stock = stock;
        IsActive = isActive;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }

    public int Price { get; set; }

    public int? Stock { get; set; }

    public bool IsActive { get; set; }

    public ICollection<MarketOrder> Orders { get; set; }
}
