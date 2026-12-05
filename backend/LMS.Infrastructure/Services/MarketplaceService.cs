using LMS.Application.Constants;
using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Application.Services;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class MarketplaceService(
    ApplicationDbContext context,
    IFileStorageService fileStorage) : IMarketplaceService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IFileStorageService _fileStorage = fileStorage;

    public async Task<MarketItemModel[]> GetItemsAsync(bool includeInactive)
    {
        var query = _context.MarketItems.AsNoTracking();

        if (!includeInactive)
            query = query.Where(item => item.IsActive);

        var items = await query
            .OrderBy(item => item.Price)
            .ThenBy(item => item.Name)
            .ToArrayAsync();

        return items.Select(item => item.MapToModel()).ToArray();
    }

    public async Task<Guid> CreateItemAsync(CreateMarketItemRequest request)
    {
        var item = new MarketItem(
            request.Name!.Trim(),
            NullIfBlank(request.Description),
            NullIfBlank(request.ImageUrl),
            request.Price!.Value,
            request.Stock,
            request.IsActive);

        _context.MarketItems.Add(item);
        await _context.SaveChangesAsync();

        return item.Id;
    }

    public async Task UpdateItemAsync(Guid itemId, UpdateMarketItemRequest request)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Lock the row so a concurrent purchase cannot be overwritten by this edit (and vice versa).
        var item = await LockItemAsync(itemId)
            ?? throw new MarketItemNotFoundException(itemId);

        item.Name = request.Name!.Trim();
        item.Description = NullIfBlank(request.Description);
        item.ImageUrl = NullIfBlank(request.ImageUrl);
        item.Price = request.Price!.Value;
        item.Stock = request.Stock;
        item.IsActive = request.IsActive;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task DeleteItemAsync(Guid itemId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var item = await LockItemAsync(itemId);

        if (item is null)
            return;

        if (await _context.MarketOrders.AnyAsync(order => order.ItemId == itemId))
            throw new ParameterValidationException("itemId",
                "This item has orders and cannot be deleted; deactivate it instead.");

        _context.MarketItems.Remove(item);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<string> UploadImageAsync(Stream content, string fileName)
    {
        var validated = await ImageUploadHelper.ValidateAsync(content, fileName);

        return await _fileStorage.SaveAsync(validated, "market-items", fileName);
    }

    public async Task<MarketBalanceModel> GetBalanceAsync(Guid studentId)
    {
        var earned = await GetEarnedPointsAsync(studentId);
        var spent = await GetSpentCoinsAsync(studentId);

        // The balance can go negative if grades are lowered after coins were spent.
        return new MarketBalanceModel
        {
            Earned = earned,
            Spent = (int)Math.Min(spent, int.MaxValue),
            Balance = (int)Math.Clamp(earned - spent, int.MinValue, int.MaxValue),
        };
    }

    public async Task<MarketOrderModel> PurchaseAsync(Guid studentId, Guid itemId)
    {
        var student = await _context.Students
            .AsNoTracking()
            .Where(student => student.Id == studentId && !student.IsDeleted)
            .Select(student => new { student.IsFrozen })
            .FirstOrDefaultAsync()
            ?? throw new StudentNotFoundException(studentId);

        if (student.IsFrozen)
            throw new ForbiddenException();

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentWalletLockAsync(studentId);

        var item = await LockItemAsync(itemId);

        if (item is null || !item.IsActive)
            throw new MarketItemNotFoundException(itemId);

        var balance = (long)await GetEarnedPointsAsync(studentId) - await GetSpentCoinsAsync(studentId);

        if (balance < item.Price)
            throw new ParameterValidationException("itemId", "You don't have enough coins for this item.");

        if (item.Stock.HasValue)
        {
            var reserved = await _context.MarketItems
                .Where(row => row.Id == itemId && row.Stock > 0)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.Stock, row => row.Stock - 1));

            if (reserved == 0)
                throw new ParameterValidationException("itemId", "This item is out of stock.");
        }

        var order = new MarketOrder(studentId, item);

        _context.MarketOrders.Add(order);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return order.MapToModel();
    }

    public async Task<MarketOrderModel[]> GetStudentOrdersAsync(Guid studentId)
    {
        var orders = await _context.MarketOrders
            .AsNoTracking()
            .Include(order => order.Item)
            .Where(order => order.StudentId == studentId)
            .OrderByDescending(order => order.Created)
            .ToArrayAsync();

        return orders.Select(order => order.MapToModel()).ToArray();
    }

    public async Task<Page<MarketOrderModel>> GetOrdersAsync(int skip = 0, int take = 15, MarketOrderStatus? status = null)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<MarketOrderModel>();

        // Orders of soft-deleted students must stay visible so they can still be fulfilled or cancelled.
        var query = _context.MarketOrders.IgnoreQueryFilters().AsNoTracking();

        if (status.HasValue)
            query = query.Where(order => order.Status == status.Value);

        var count = await query.CountAsync();

        var orders = await query
            .Include(order => order.Item)
            .Include(order => order.Student!)
                .ThenInclude(student => student.Group)
            .OrderBy(order => order.Status)
            .ThenByDescending(order => order.Created)
            .Skip(skip)
            .Take(take)
            .ToArrayAsync();

        return new Page<MarketOrderModel>
        {
            Count = count,
            Items = orders.Select(order => order.MapToModel()).ToArray(),
            HasMore = skip + orders.Length < count,
        };
    }

    public async Task UpdateOrderStatusAsync(Guid orderId, UpdateMarketOrderStatusRequest request)
    {
        var status = request.Status!.Value;

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var order = await _context.MarketOrders
            .AsNoTracking()
            .Where(order => order.Id == orderId)
            .Select(order => new { order.ItemId })
            .FirstOrDefaultAsync()
            ?? throw new MarketOrderNotFoundException(orderId);

        var processedAt = DateTime.UtcNow;

        var updated = await _context.MarketOrders
            .Where(order => order.Id == orderId && order.Status == MarketOrderStatus.Pending)
            .ExecuteUpdateAsync(set => set
                .SetProperty(order => order.Status, status)
                .SetProperty(order => order.ProcessedAt, processedAt));

        if (updated == 0)
            throw new ParameterValidationException("orderId", "Only pending orders can be updated.");

        if (status == MarketOrderStatus.Cancelled)
        {
            await _context.MarketItems
                .Where(item => item.Id == order.ItemId && item.Stock != null)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.Stock, item => item.Stock + 1));
        }

        await transaction.CommitAsync();
    }

    private async Task<int> GetEarnedPointsAsync(Guid studentId)
    {
        var homework = await _context.HomeworkSubmissions
            .Where(submission => submission.StudentId == studentId && submission.Point != null)
            .SumAsync(submission => submission.Point!.Value);

        var exams = await _context.ExamSubmissions
            .Where(submission => submission.StudentId == studentId)
            .CountedForPoints(_context)
            .SumAsync(submission => submission.Grade!.Value);

        var lessons = await _context.LessonAttendances
            .Where(attendance => attendance.StudentId == studentId && attendance.Mark != null)
            .SumAsync(attendance => attendance.Mark!.Value);

        return homework + exams + lessons;
    }

    private async Task<long> GetSpentCoinsAsync(Guid studentId)
    {
        return await _context.MarketOrders
            .Where(order => order.StudentId == studentId && order.Status != MarketOrderStatus.Cancelled)
            .SumAsync(order => (long)order.Price);
    }

    private Task<MarketItem?> LockItemAsync(Guid itemId) =>
        _context.MarketItems
            .FromSqlInterpolated($"SELECT * FROM \"MarketItems\" WHERE \"Id\" = {itemId} FOR UPDATE")
            .FirstOrDefaultAsync();

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
