using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class CouponService(ApplicationDbContext context) : ICouponService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<CouponModel[]> GetAllAsync()
    {
        return await _context.Coupons
            .OrderByDescending(c => c.Created)
            .Select(c => new CouponModel
            {
                Id = c.Id,
                Code = c.Code,
                DiscountPercentage = c.DiscountPercentage,
                MaxUsages = c.MaxUsages,
                CurrentUsages = c.CurrentUsages,
                ValidFrom = c.ValidFrom,
                ValidTo = c.ValidTo,
                IsActive = c.IsActive,
                Description = c.Description,
                CreatedAt = c.Created
            })
            .ToArrayAsync();
    }

    public async Task<CouponModel> ValidateAsync(string code)
    {
        var now = DateTime.UtcNow;
        var coupon = await _context.Coupons
            .FirstOrDefaultAsync(c => c.Code == code.ToUpperInvariant()
                                   && c.IsActive
                                   && (c.ValidFrom == null || c.ValidFrom <= now)
                                   && (c.ValidTo == null || c.ValidTo >= now)
                                   && (c.MaxUsages == null || c.CurrentUsages < c.MaxUsages))
            ?? throw new CouponNotFoundException(code);

        return ToModel(coupon);
    }

    public async Task<CouponModel> CreateAsync(CreateCouponRequest request)
    {
        var normalized = request.Code.ToUpperInvariant();

        if (await _context.Coupons.AnyAsync(c => c.Code == normalized))
            throw new ParameterValidationException("Code", $"Coupon code '{normalized}' already exists.");

        var coupon = new Coupon
        {
            Id = Guid.NewGuid(),
            Code = normalized,
            DiscountPercentage = request.DiscountPercentage,
            MaxUsages = request.MaxUsages,
            CurrentUsages = 0,
            ValidFrom = request.ValidFrom,
            ValidTo = NormalizeValidTo(request.ValidTo),
            IsActive = request.IsActive,
            Description = request.Description,
            Created = DateTime.UtcNow
        };

        _context.Coupons.Add(coupon);
        await _context.SaveChangesAsync();
        return ToModel(coupon);
    }

    public async Task<CouponModel> UpdateAsync(Guid id, UpdateCouponRequest request)
    {
        var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new CouponNotFoundException(id);

        var normalized = request.Code.ToUpperInvariant();

        if (await _context.Coupons.AnyAsync(c => c.Code == normalized && c.Id != id))
            throw new ParameterValidationException("Code", $"Coupon code '{normalized}' already exists.");

        coupon.Code = normalized;
        coupon.DiscountPercentage = request.DiscountPercentage;
        coupon.MaxUsages = request.MaxUsages;
        coupon.ValidFrom = request.ValidFrom;
        coupon.ValidTo = NormalizeValidTo(request.ValidTo);
        coupon.IsActive = request.IsActive;
        coupon.Description = request.Description;

        await _context.SaveChangesAsync();
        return ToModel(coupon);
    }

    public async Task DeleteAsync(Guid id)
    {
        var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new CouponNotFoundException(id);

        _context.Coupons.Remove(coupon);
        await _context.SaveChangesAsync();
    }

    private static DateTime? NormalizeValidTo(DateTime? validTo) =>
        validTo.HasValue
            ? DateTime.SpecifyKind(validTo.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc)
            : null;

    private static CouponModel ToModel(Coupon c) => new()
    {
        Id = c.Id,
        Code = c.Code,
        DiscountPercentage = c.DiscountPercentage,
        MaxUsages = c.MaxUsages,
        CurrentUsages = c.CurrentUsages,
        ValidFrom = c.ValidFrom,
        ValidTo = c.ValidTo,
        IsActive = c.IsActive,
        Description = c.Description,
        CreatedAt = c.Created
    };
}
