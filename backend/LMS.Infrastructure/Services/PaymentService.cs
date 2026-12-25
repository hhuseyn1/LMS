using LMS.Application.Constants;
using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Application.Models;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LMS.Infrastructure.Services;

public class PaymentService(
    ApplicationDbContext context,
    IEmailService emailService,
    IUserService userService,
    ILogger<PaymentService> logger) : IPaymentService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IEmailService _email = emailService;
    private readonly IUserService _users = userService;
    private readonly ILogger<PaymentService> _logger = logger;

    public async Task<PaymentScheduleModel[]> GetSchedulesAsync(Guid studentId, Guid currentUserId, Roles currentUserRole)
    {
        if (currentUserRole == Roles.Student && currentUserId != studentId)
            throw new ForbiddenException();

        var schedules = await _context.PaymentSchedules
            .Where(schedule => schedule.StudentId == studentId)
            .Include(schedule => schedule.Installments)
            .OrderByDescending(schedule => schedule.Created)
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return schedules.Select(schedule => new PaymentScheduleModel
        {
            Id = schedule.Id,
            Description = schedule.Description,
            CreatedAt = BakuTimeConverter.ToBaku(schedule.Created),
            Installments = schedule.Installments
                .OrderBy(installment => installment.DueDate)
                .Select(installment => new PaymentInstallmentModel
                {
                    Id = installment.Id,
                    DueDate = installment.DueDate,
                    Amount = installment.Amount,
                    Label = installment.Label,
                    IsPaid = installment.PaidAt.HasValue,
                    PaidAt = BakuTimeConverter.ToBaku(installment.PaidAt),
                    PaymentNote = installment.PaymentNote,
                    DaysOverdue = installment.PaidAt.HasValue ? 0 : Math.Max(0, today.DayNumber - installment.DueDate.DayNumber)
                })
                .ToArray()
        }).ToArray();
    }

    public async Task<PaymentScheduleModel> CreateScheduleAsync(Guid studentId, CreatePaymentScheduleRequest request, Guid createdByUserId)
    {
        _ = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        await GuardActiveScheduleAsync(studentId);

        var schedule = new PaymentSchedule
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            Description = request.Description,
            CreatedById = createdByUserId,
            Created = DateTime.UtcNow,
            Installments = request.Installments.Select(requestInstallment => new PaymentInstallment
            {
                Id = Guid.NewGuid(),
                DueDate = requestInstallment.DueDate,
                Amount = requestInstallment.Amount,
                Label = requestInstallment.Label,
                Created = DateTime.UtcNow
            }).ToList()
        };

        _context.PaymentSchedules.Add(schedule);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new PaymentScheduleModel
        {
            Id = schedule.Id,
            Description = schedule.Description,
            CreatedAt = BakuTimeConverter.ToBaku(schedule.Created),
            Installments = schedule.Installments.Select(installment => new PaymentInstallmentModel
            {
                Id = installment.Id,
                DueDate = installment.DueDate,
                Amount = installment.Amount,
                Label = installment.Label,
                IsPaid = false
            }).ToArray()
        };
    }

    public async Task<PaymentScheduleModel> CreateScheduleFromPlanAsync(Guid studentId, CreateScheduleFromPlanRequest request, Guid createdByUserId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var model = await CreateScheduleFromPlanCoreAsync(studentId, request, createdByUserId);

        await transaction.CommitAsync();
        return model;
    }

    private async Task<PaymentScheduleModel> CreateScheduleFromPlanCoreAsync(Guid studentId, CreateScheduleFromPlanRequest request, Guid createdByUserId)
    {
        var student = await _context.Students
            .Include(s => s.Group).ThenInclude(g => g!.Faculty)
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        await GuardActiveScheduleAsync(studentId);

        var plan = await _context.PaymentPlanTypes.FirstOrDefaultAsync(p => p.Id == request.PaymentPlanTypeId && p.IsActive)
            ?? throw new PaymentPlanTypeNotFoundException(request.PaymentPlanTypeId);

        var basePrice = request.BaseCoursePrice
            ?? student.Group?.Faculty?.BasePrice
            ?? throw new ParameterValidationException("BaseCoursePrice",
                "No base price found. Set a faculty base price or provide it manually.");

        var discountPct = request.DiscountPercentage ?? 0;

        var planDiscountMultiplier = 1m - plan.DiscountPercentage / 100m;
        var discountMultiplier = 1m - discountPct / 100m;
        var discountedTotal = basePrice * planDiscountMultiplier * discountMultiplier;

        var effectiveDuration = request.OverrideDurationMonths ?? plan.TotalDurationMonths;

        if (effectiveDuration <= 0)
            throw new ParameterValidationException("OverrideDurationMonths", "Duration must be greater than 0.");

        var installments = GenerateInstallments(plan, request.StartDate, effectiveDuration, discountedTotal);

        var schedule = new PaymentSchedule
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            Description = request.Description ?? plan.Name,
            CreatedById = createdByUserId,
            Created = DateTime.UtcNow,
            PaymentPlanTypeId = plan.Id,
            BaseCoursePrice = basePrice,
            DiscountPct = discountPct > 0 ? discountPct : null,
            Installments = installments
        };

        _context.PaymentSchedules.Add(schedule);
        await _context.SaveChangesAsync();

        return new PaymentScheduleModel
        {
            Id = schedule.Id,
            Description = schedule.Description,
            CreatedAt = BakuTimeConverter.ToBaku(schedule.Created),
            Installments = schedule.Installments.Select(i => new PaymentInstallmentModel
            {
                Id = i.Id,
                DueDate = i.DueDate,
                Amount = i.Amount,
                Label = i.Label,
                IsPaid = false
            }).ToArray()
        };
    }

    public async Task<PaymentScheduleModel> SwitchPaymentPlanAsync(Guid studentId, Guid scheduleId, SwitchPaymentPlanRequest request, Guid callerId)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ParameterValidationException("Reason", "A reason is required to switch plans.");

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var schedule = await _context.PaymentSchedules
            .Include(s => s.Installments)
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.StudentId == studentId)
            ?? throw new PaymentScheduleNotFoundException(scheduleId);

        var hasPaid = schedule.Installments.Any(i => i.PaidAt.HasValue);
        if (!hasPaid)
            throw new ParameterValidationException("scheduleId",
                "This schedule has no paid installments yet. Delete it and create a new one instead of switching.");

        var unpaid = schedule.Installments
            .Where(i => i.PaidAt == null && i.CancelledAt == null)
            .ToList();

        var now = DateTime.UtcNow;
        var cancelReason = $"Plan switch: {request.Reason!.Trim()}";
        foreach (var installment in unpaid)
        {
            installment.CancelledAt = now;
            installment.CancelledById = callerId;
            installment.CancelReason = cancelReason;
        }

        await _context.SaveChangesAsync();

        var newSchedule = await CreateScheduleFromPlanCoreAsync(studentId, new CreateScheduleFromPlanRequest
        {
            PaymentPlanTypeId = request.NewPaymentPlanTypeId,
            StartDate = request.NewStartDate,
            DiscountPercentage = request.DiscountPercentage
        }, callerId);

        await transaction.CommitAsync();
        return newSchedule;
    }

    private async Task GuardActiveScheduleAsync(Guid studentId)
    {

        var hasActive = await _context.PaymentSchedules
            .AnyAsync(s => s.StudentId == studentId
                        && s.Installments.Any(i => !i.PaidAt.HasValue && i.CancelledAt == null));
        if (hasActive)
            throw new StudentAlreadyHasActiveScheduleException(studentId);
    }

    private static List<PaymentInstallment> GenerateInstallments(
        PaymentPlanType plan, DateOnly startDate, int effectiveDuration, decimal discountedTotal)
    {
        var count = (int)Math.Ceiling((double)effectiveDuration / plan.IntervalMonths);
        var amounts = InstallmentMath.Split(discountedTotal, count);
        var installments = new List<PaymentInstallment>();

        for (int i = 0; i < count; i++)
        {
            installments.Add(new PaymentInstallment
            {
                Id = Guid.NewGuid(),
                DueDate = startDate.AddMonths(i * plan.IntervalMonths),
                Amount = amounts[i],
                Label = GetInstallmentLabel(i + 1, count, plan.IntervalMonths),
                Created = DateTime.UtcNow
            });
        }

        return installments;
    }

    private static string GetInstallmentLabel(int num, int total, int intervalMonths)
    {
        if (total == 1) return "Full payment";
        var unit = intervalMonths switch
        {
            1 => "Month",
            3 => "Quarter",
            6 => "Half-year",
            12 => "Year",
            _ => $"{intervalMonths}-month period"
        };
        return $"{unit} {num} of {total}";
    }

    public async Task DeleteScheduleAsync(Guid scheduleId, Guid callerId)
    {
        var studentId = await _context.PaymentSchedules
            .Where(schedule => schedule.Id == scheduleId)
            .Select(schedule => (Guid?)schedule.StudentId)
            .FirstOrDefaultAsync()
            ?? throw new PaymentScheduleNotFoundException(scheduleId);

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var schedule = await _context.PaymentSchedules
            .Include(schedule => schedule.Installments)
            .FirstOrDefaultAsync(schedule => schedule.Id == scheduleId)
            ?? throw new PaymentScheduleNotFoundException(scheduleId);

        var unpaid = schedule.Installments
            .Where(installment => !installment.PaidAt.HasValue && installment.CancelledAt == null)
            .ToList();

        if (schedule.Installments.Any(installment => installment.PaidAt.HasValue))
        {
            // Payment history is a financial record: close the schedule instead of deleting it.
            var now = DateTime.UtcNow;
            foreach (var installment in unpaid)
            {
                installment.CancelledAt = now;
                installment.CancelledById = callerId;
                installment.CancelReason = "Schedule closed";
            }
        }
        else
        {
            _context.PaymentSchedules.Remove(schedule);
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task MarkInstallmentPaidAsync(Guid installmentId, MarkInstallmentPaidRequest request, Guid callerId)
    {
        var studentId = await _context.PaymentInstallments
            .Where(installment => installment.Id == installmentId)
            .Select(installment => (Guid?)installment.PaymentSchedule.StudentId)
            .FirstOrDefaultAsync()
            ?? throw new PaymentInstallmentNotFoundException(installmentId);

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var installment = await _context.PaymentInstallments
            .FirstOrDefaultAsync(installment => installment.Id == installmentId)
            ?? throw new PaymentInstallmentNotFoundException(installmentId);

        if (installment.CancelledAt.HasValue)
            throw new ParameterValidationException("installmentId", "This installment was cancelled and cannot be paid.");

        if (installment.PaidAt.HasValue)
            throw new ParameterValidationException("installmentId", "This installment is already marked as paid.");

        var today = BakuTimeConverter.Today;
        var paidOn = request.PaidOn ?? today;
        if (paidOn > today)
            throw new ParameterValidationException("PaidOn", "The payment date cannot be in the future.");

        installment.PaidAt = paidOn == today ? DateTime.UtcNow : BakuTimeConverter.StartOfDayUtc(paidOn);
        installment.PaidById = callerId;
        installment.PaymentNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();

        await _context.SaveChangesAsync();
        await AutoUnfreezeResolvedStudentsAsync([studentId]);
        await transaction.CommitAsync();
    }

    public async Task MarkInstallmentUnpaidAsync(Guid installmentId)
    {
        var studentId = await _context.PaymentInstallments
            .Where(installment => installment.Id == installmentId)
            .Select(installment => (Guid?)installment.PaymentSchedule.StudentId)
            .FirstOrDefaultAsync()
            ?? throw new PaymentInstallmentNotFoundException(installmentId);

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var installment = await _context.PaymentInstallments
            .FirstOrDefaultAsync(installment => installment.Id == installmentId)
            ?? throw new PaymentInstallmentNotFoundException(installmentId);

        if (!installment.PaidAt.HasValue)
            throw new ParameterValidationException("installmentId", "This installment is not marked as paid.");

        installment.PaidAt = null;
        installment.PaidById = null;
        installment.PaymentNote = null;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task FreezeStudentAsync(Guid studentId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var student = await _context.Students
            .Include(student => student.PaymentSchedules)
            .ThenInclude(schedule => schedule.Installments)
            .FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var today = BakuTimeConverter.Today;
        var hasLongOverdue = student.PaymentSchedules
            .SelectMany(schedule => schedule.Installments)
            .Any(installment => !installment.PaidAt.HasValue && installment.CancelledAt == null
                && today.DayNumber - installment.DueDate.DayNumber >= AppConstants.FreezeOverdueDays);

        if (!hasLongOverdue)
            throw new ParameterValidationException("studentId", $"No unpaid installments are overdue by {AppConstants.FreezeOverdueDays} or more days.");

        student.IsFrozen = true;
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        await _users.DeleteUserSessionsAsync(studentId);
    }

    public async Task UnfreezeStudentAsync(Guid studentId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        student.IsFrozen = false;
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<Page<OverdueStudentModel>> GetOverdueStudentsAsync(int skip = 0, int take = 15, string? orderBy = null, bool isDescending = true, string? filterBy = null, string? filterValue = null)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<OverdueStudentModel>();

        var today = BakuTimeConverter.Today;

        var grouped = _context.PaymentInstallments
            .Where(i => i.PaidAt == null && i.CancelledAt == null && i.DueDate < today)
            .GroupBy(i => i.PaymentSchedule.StudentId)
            .Select(g => new
            {
                StudentId = g.Key,
                MinDueDate = g.Min(x => x.DueDate),
                OverdueAmount = g.Sum(x => x.Amount),
                OverdueInstallments = g.Count()
            });

        var joined = from o in grouped
                     join s in _context.Students on o.StudentId equals s.Id
                     select new
                     {
                         o.StudentId,
                         o.MinDueDate,
                         o.OverdueAmount,
                         o.OverdueInstallments,
                         s.Name,
                         s.Surname,
                         s.Email,
                         s.IsFrozen,
                         GroupName = s.Group != null ? s.Group.Name : null
                     };

        if (!string.IsNullOrWhiteSpace(filterBy) && !string.IsNullOrWhiteSpace(filterValue))
        {
            var pattern = $"%{QueryableExtensions.EscapeLikePattern(filterValue.Trim())}%";
            joined = filterBy.ToLowerInvariant() switch
            {
                "fullname" => joined.Where(x => EF.Functions.ILike(x.Name + " " + x.Surname, pattern)),
                "groupname" => joined.Where(x => x.GroupName != null && EF.Functions.ILike(x.GroupName, pattern)),
                _ => joined
            };
        }

        var count = await joined.CountAsync();

        joined = orderBy?.ToLowerInvariant() switch
        {
            "fullname" => isDescending
                ? joined.OrderByDescending(x => x.Name).ThenByDescending(x => x.Surname)
                : joined.OrderBy(x => x.Name).ThenBy(x => x.Surname),
            "groupname" => isDescending
                ? joined.OrderByDescending(x => x.GroupName)
                : joined.OrderBy(x => x.GroupName),
            _ => isDescending
                ? joined.OrderBy(x => x.MinDueDate)
                : joined.OrderByDescending(x => x.MinDueDate)
        };

        var rows = await joined.Skip(skip).Take(take).ToListAsync();

        var items = rows.Select(x => new OverdueStudentModel
        {
            StudentId = x.StudentId,
            FullName = $"{x.Name} {x.Surname}",
            GroupName = x.GroupName,
            Email = x.Email,
            DaysOverdue = today.DayNumber - x.MinDueDate.DayNumber,
            OverdueInstallments = x.OverdueInstallments,
            OverdueAmount = x.OverdueAmount,
            IsFrozen = x.IsFrozen
        }).ToArray();

        return new Page<OverdueStudentModel>
        {
            Count = count,
            Items = items
        };
    }

    public async Task ApplyOverdueFreezePolicyAsync(CancellationToken ct = default)
    {
        var today = BakuTimeConverter.Today;

        var freezeCutoff = today.AddDays(-AppConstants.FreezeOverdueDays);

        var overdue = _context.Students
            .Where(s => !s.IsFrozen && s.PaymentSchedules.Any(ps => ps.Installments.Any(i =>
                i.PaidAt == null && i.CancelledAt == null && i.DueDate <= freezeCutoff)));

        var settled = _context.Students
            .Where(s => s.IsFrozen && !s.PaymentSchedules.Any(ps => ps.Installments.Any(i =>
                i.PaidAt == null && i.CancelledAt == null && i.DueDate < today)));

        var emails = new List<EmailMessage>();
        foreach (var studentId in await overdue.Select(s => s.Id).ToListAsync(ct))
        {
            var student = await SetFrozenAsync(overdue, studentId, true, ct);
            if (student is null)
                continue;

            await _users.DeleteUserSessionsAsync(studentId);
            emails.Add(_email.BuildAccountFrozen(student.Email, $"{student.Name} {student.Surname}"));
        }

        foreach (var studentId in await settled.Select(s => s.Id).ToListAsync(ct))
            await SetFrozenAsync(settled, studentId, false, ct);

        if (emails.Count > 0)
        {
            try
            {
                await _email.SendBatchAsync(emails, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send account-frozen notification emails; freeze policy already applied.");
            }
        }
    }

    /// <summary>
    /// Changes one student under the schedule lock, and only if they still match, so a payment recorded
    /// while the policy runs is not overlooked. Returns null when nothing had to change.
    /// </summary>
    private async Task<Student?> SetFrozenAsync(IQueryable<Student> candidates, Guid studentId, bool frozen, CancellationToken ct)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var student = await candidates.FirstOrDefaultAsync(s => s.Id == studentId, ct);
        if (student is null)
            return null;

        student.IsFrozen = frozen;
        await _context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return student;
    }

    private async Task AutoUnfreezeResolvedStudentsAsync(IReadOnlyCollection<Guid> studentIds)
    {
        if (studentIds.Count == 0)
            return;

        var today = BakuTimeConverter.Today;

        var resolved = await _context.Students
            .Where(s => studentIds.Contains(s.Id) && s.IsFrozen && !s.PaymentSchedules.Any(ps => ps.Installments.Any(i =>
                i.PaidAt == null && i.CancelledAt == null && i.DueDate < today)))
            .ToListAsync();

        if (resolved.Count == 0)
            return;

        foreach (var student in resolved)
            student.IsFrozen = false;

        await _context.SaveChangesAsync();
    }
}
