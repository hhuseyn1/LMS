using LMS.Application.Helpers;
using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class MarketplaceExtensions
{
    public static MarketItemModel MapToModel(this MarketItem item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Description = item.Description,
        ImageUrl = item.ImageUrl,
        Price = item.Price,
        Stock = item.Stock,
        IsActive = item.IsActive,
        Created = BakuTimeConverter.ToBaku(item.Created),
    };

    public static MarketOrderModel MapToModel(this MarketOrder order) => new()
    {
        Id = order.Id,
        StudentId = order.StudentId,
        StudentName = order.Student is null ? null : $"{order.Student.Name} {order.Student.Surname}",
        GroupName = order.Student?.Group?.Name,
        ItemId = order.ItemId,
        ItemName = order.ItemName,
        ItemImageUrl = order.Item?.ImageUrl,
        Price = order.Price,
        Status = order.Status,
        Created = BakuTimeConverter.ToBaku(order.Created),
        ProcessedAt = order.ProcessedAt.HasValue ? BakuTimeConverter.ToBaku(order.ProcessedAt.Value) : null,
    };
}
