using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IMarketplaceService
{
    Task<MarketItemModel[]> GetItemsAsync(bool includeInactive);
    Task<Guid> CreateItemAsync(CreateMarketItemRequest request);
    Task UpdateItemAsync(Guid itemId, UpdateMarketItemRequest request);
    Task DeleteItemAsync(Guid itemId);
    Task<string> UploadImageAsync(Stream content, string fileName);

    Task<MarketBalanceModel> GetBalanceAsync(Guid studentId);
    Task<MarketOrderModel> PurchaseAsync(Guid studentId, Guid itemId);
    Task<MarketOrderModel[]> GetStudentOrdersAsync(Guid studentId);

    Task<Page<MarketOrderModel>> GetOrdersAsync(int skip = 0, int take = 15, MarketOrderStatus? status = null);
    Task UpdateOrderStatusAsync(Guid orderId, UpdateMarketOrderStatusRequest request);
}
