using LMS.Application.Constants;
using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Application.Models.Requests;
using LMS.Application.Validators.Support;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class SupportService(ApplicationDbContext context, IAiCategorizationService ai) : ISupportService
{
    private static readonly Dictionary<SupportCategory, string> CategoryLabels = new()
    {
        [SupportCategory.TechnicalError] = "Technical Error Report",
        [SupportCategory.AboutTeacher] = "About Teacher",
        [SupportCategory.AboutLesson] = "About Lesson",
        [SupportCategory.AboutCourse] = "About Course",
        [SupportCategory.AboutAnotherStudent] = "About Another Student",
        [SupportCategory.Other] = "Other",
        [SupportCategory.TeacherTechnicalSupport] = "Teacher Technical Support",
    };

    public async Task<Guid> CreateTicketAsync(Guid creatorId, Roles creatorRole, CreateSupportTicketRequest request)
    {
        string creatorName;
        SupportCategory category;

        if (creatorRole == Roles.Teacher)
        {
            var teacher = await context.Teachers.FindAsync(creatorId)
                ?? throw new TeacherNotFoundException(creatorId);
            creatorName = $"{teacher.Name} {teacher.Surname}";
            category = SupportCategory.TeacherTechnicalSupport;
        }
        else
        {
            var student = await context.Students.FindAsync(creatorId)
                ?? throw new StudentNotFoundException(creatorId);
            creatorName = $"{student.Name} {student.Surname}";
            category = await ai.CategorizeAsync(request.Title, request.InitialMessage);
        }

        var ticket = new SupportTicket
        {
            CreatorId = creatorId,
            CreatorRole = creatorRole,
            CreatorName = creatorName,
            Title = request.Title,
            InitialMessage = request.InitialMessage,
            Category = category,
        };

        context.SupportTickets.Add(ticket);
        await context.SaveChangesAsync();
        return ticket.Id;
    }

    public async Task<Page<SupportTicketModel>> GetTicketsAsync(Guid userId, Roles role, int skip = 0, int take = 20, SupportTicketStatus? status = null)
    {
        skip = Math.Max(0, skip);
        take = Math.Clamp(take, 1, AppConstants.MaxPageSize);

        var query = context.SupportTickets
            .Include(t => t.Messages)
            .AsQueryable();

        if (role is Roles.Student or Roles.Teacher)
            query = query.Where(t => t.CreatorId == userId);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        var count = await query.CountAsync();
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip(skip)
            .Take(take)
            .Select(t => new SupportTicketModel
            {
                Id = t.Id,
                CreatorId = t.CreatorId,
                CreatorRole = t.CreatorRole,
                CreatorName = t.CreatorName,
                Title = t.Title,
                Category = t.Category,
                Status = t.Status,
                CreatedAt = BakuTimeConverter.ToBaku(t.CreatedAt),
                MessageCount = t.Messages.Count,
            })
            .ToListAsync();

        return new Page<SupportTicketModel> { Items = items, Count = count };
    }

    public async Task<SupportTicketDetailModel> GetTicketDetailAsync(Guid ticketId, Guid userId, Roles role)
    {
        var ticket = await context.SupportTickets
            .Include(t => t.Messages.OrderBy(m => m.SentAt))
            .FirstOrDefaultAsync(t => t.Id == ticketId)
            ?? throw new SupportTicketNotFoundException(ticketId);

        if (role is Roles.Student or Roles.Teacher && ticket.CreatorId != userId)
            throw new ForbiddenException();

        return new SupportTicketDetailModel
        {
            Id = ticket.Id,
            CreatorId = ticket.CreatorId,
            CreatorRole = ticket.CreatorRole,
            CreatorName = ticket.CreatorName,
            Title = ticket.Title,
            InitialMessage = ticket.InitialMessage,
            Category = ticket.Category,
            Status = ticket.Status,
            CreatedAt = BakuTimeConverter.ToBaku(ticket.CreatedAt),
            ResolvedAt = BakuTimeConverter.ToBaku(ticket.ResolvedAt),
            Messages = ticket.Messages.Select(m => new SupportMessageModel
            {
                Id = m.Id,
                TicketId = m.TicketId,
                SenderId = m.SenderId,
                SenderName = m.SenderName,
                Content = m.Content,
                SentAt = BakuTimeConverter.ToBaku(m.SentAt),
                IsFromStaff = m.IsFromStaff,
            }).ToList(),
        };
    }

    public async Task<bool> CanAccessTicketAsync(Guid ticketId, Guid userId, Roles role)
    {
        if (role is Roles.Admin or Roles.Manager)
            return true;

        var ticket = await context.SupportTickets.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == ticketId)
            ?? throw new SupportTicketNotFoundException(ticketId);

        return ticket.CreatorId == userId;
    }

    public async Task<SupportMessageModel> SaveMessageAsync(Guid ticketId, Guid senderId, string content, bool isFromStaff)
    {
        content = content?.Trim() ?? string.Empty;
        if (content.Length == 0)
            throw new ParameterValidationException("content", "Write a message first.");
        if (content.Length > CreateSupportTicketRequestValidator.MaxMessageLength)
            throw new ParameterValidationException("content", $"Messages can be at most {CreateSupportTicketRequestValidator.MaxMessageLength} characters.");

        var ticket = await context.SupportTickets.FindAsync(ticketId)
            ?? throw new SupportTicketNotFoundException(ticketId);

        if (ticket.Status == SupportTicketStatus.Closed)
            throw new ParameterValidationException("ticketId", "This ticket is closed.");

        if (isFromStaff && ticket.Status == SupportTicketStatus.Open)
            ticket.Status = SupportTicketStatus.InProgress;

        var sender = await context.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == senderId)
            ?? throw new UserNotFoundException(senderId);
        var senderName = $"{sender.Name} {sender.Surname}";

        var msg = new SupportMessage
        {
            TicketId = ticketId,
            SenderId = senderId,
            SenderName = senderName,
            Content = content,
            IsFromStaff = isFromStaff,
        };

        context.SupportMessages.Add(msg);
        await context.SaveChangesAsync();

        return new SupportMessageModel
        {
            Id = msg.Id,
            TicketId = msg.TicketId,
            SenderId = msg.SenderId,
            SenderName = msg.SenderName,
            Content = msg.Content,
            SentAt = BakuTimeConverter.ToBaku(msg.SentAt),
            IsFromStaff = msg.IsFromStaff,
        };
    }

    public async Task UpdateStatusAsync(Guid ticketId, SupportTicketStatus status)
    {
        var ticket = await context.SupportTickets.FindAsync(ticketId)
            ?? throw new SupportTicketNotFoundException(ticketId);

        ticket.Status = status;
        if (status is SupportTicketStatus.Resolved or SupportTicketStatus.Closed)
            ticket.ResolvedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();
    }

    public async Task CloseOwnTicketAsync(Guid ticketId, Guid userId)
    {
        var ticket = await context.SupportTickets.FindAsync(ticketId)
            ?? throw new SupportTicketNotFoundException(ticketId);

        if (ticket.CreatorId != userId)
            throw new ForbiddenException();

        if (ticket.Status == SupportTicketStatus.Closed)
            return;

        ticket.Status = SupportTicketStatus.Closed;
        ticket.ResolvedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();
    }

    public async Task<SupportAnalyticsModel> GetAnalyticsAsync()
    {
        var total = await context.SupportTickets.CountAsync();

        var categoryStats = await context.SupportTickets
            .GroupBy(t => t.Category)
            .Select(g => new { Category = g.Key, Count = g.Count() })
            .ToListAsync();

        var statusStats = await context.SupportTickets
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        return new SupportAnalyticsModel
        {
            TotalTickets = total,
            CategoryBreakdown = categoryStats
                .OrderByDescending(x => x.Count)
                .Select(x => new CategoryStat
                {
                    Category = x.Category,
                    Label = CategoryLabels.GetValueOrDefault(x.Category, x.Category.ToString()),
                    Count = x.Count,
                    Percentage = total > 0 ? Math.Round(x.Count * 100.0 / total, 1) : 0,
                })
                .ToList(),
            StatusBreakdown = statusStats
                .Select(x => new StatusStat { Status = x.Status, Count = x.Count })
                .ToList(),
        };
    }
}
