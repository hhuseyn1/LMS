using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class PaymentPlanTypeService(ApplicationDbContext context) : IPaymentPlanTypeService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<PaymentPlanTypeModel[]> GetAllAsync()
    {
        return await _context.PaymentPlanTypes
            .OrderBy(p => p.Created)
            .Select(p => new PaymentPlanTypeModel
            {
                Id = p.Id,
                Name = p.Name,
                IntervalMonths = p.IntervalMonths,
                TotalDurationMonths = p.TotalDurationMonths,
                DiscountPercentage = p.DiscountPercentage,
                Description = p.Description,
                IsActive = p.IsActive,
                CreatedAt = BakuTimeConverter.ToBaku(p.Created)
            })
            .ToArrayAsync();
    }

    public async Task<PaymentPlanTypeModel> CreateAsync(CreatePaymentPlanTypeRequest request)
    {
        if (request.IntervalMonths <= 0)
            throw new ParameterValidationException("IntervalMonths", "Interval must be greater than 0.");
        if (request.TotalDurationMonths <= 0)
            throw new ParameterValidationException("TotalDurationMonths", "Total duration must be greater than 0.");
        if (request.TotalDurationMonths < request.IntervalMonths)
            throw new ParameterValidationException("TotalDurationMonths", "Total duration cannot be less than the payment interval.");

        var plan = new PaymentPlanType
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            IntervalMonths = request.IntervalMonths,
            TotalDurationMonths = request.TotalDurationMonths,
            DiscountPercentage = request.DiscountPercentage,
            Description = request.Description,
            IsActive = request.IsActive,
            Created = DateTime.UtcNow
        };

        _context.PaymentPlanTypes.Add(plan);
        await _context.SaveChangesAsync();

        return ToModel(plan);
    }

    public async Task<PaymentPlanTypeModel> UpdateAsync(Guid id, UpdatePaymentPlanTypeRequest request)
    {
        if (request.IntervalMonths <= 0)
            throw new ParameterValidationException("IntervalMonths", "Interval must be greater than 0.");
        if (request.TotalDurationMonths <= 0)
            throw new ParameterValidationException("TotalDurationMonths", "Total duration must be greater than 0.");
        if (request.TotalDurationMonths < request.IntervalMonths)
            throw new ParameterValidationException("TotalDurationMonths", "Total duration cannot be less than the payment interval.");

        var plan = await _context.PaymentPlanTypes.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new PaymentPlanTypeNotFoundException(id);

        plan.Name = request.Name;
        plan.IntervalMonths = request.IntervalMonths;
        plan.TotalDurationMonths = request.TotalDurationMonths;
        plan.DiscountPercentage = request.DiscountPercentage;
        plan.Description = request.Description;
        plan.IsActive = request.IsActive;

        await _context.SaveChangesAsync();
        return ToModel(plan);
    }

    public async Task DeleteAsync(Guid id)
    {
        var plan = await _context.PaymentPlanTypes.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new PaymentPlanTypeNotFoundException(id);

        _context.PaymentPlanTypes.Remove(plan);
        await _context.SaveChangesAsync();
    }

    private static PaymentPlanTypeModel ToModel(PaymentPlanType p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        IntervalMonths = p.IntervalMonths,
        TotalDurationMonths = p.TotalDurationMonths,
        DiscountPercentage = p.DiscountPercentage,
        Description = p.Description,
        IsActive = p.IsActive,
        CreatedAt = BakuTimeConverter.ToBaku(p.Created)
    };
}
