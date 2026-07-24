using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class GroupScheduleService(ApplicationDbContext context, IGroupService groupService) : IGroupScheduleService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IGroupService _groupService = groupService;

    public async Task<GroupScheduleRuleModel[]> GetRulesForGroupAsync(Guid groupId)
    {
        var groupExists = await _context.Groups.AnyAsync(group => group.Id == groupId);

        if (!groupExists)
            throw new GroupNotFoundException(groupId);

        return await _context.GroupScheduleRules
            .Include(rule => rule.Room)
            .Include(rule => rule.MainTeacher)
            .AsNoTracking()
            .Where(rule => rule.GroupId == groupId)
            .OrderBy(rule => rule.DayOfWeek)
            .ThenBy(rule => rule.StartTime)
            .Select(rule => rule.MapToModel())
            .ToArrayAsync();
    }

    public async Task<GroupScheduleRuleModel> GetRuleByIdAsync(Guid groupId, Guid ruleId)
    {
        var rule = await _context.GroupScheduleRules
           .Include(rule => rule.Room)
           .Include(rule => rule.MainTeacher)
           .AsNoTracking()
           .Where(rule => rule.Id == ruleId && rule.GroupId == groupId)
           .Select(rule => rule.MapToModel())
           .FirstOrDefaultAsync();

        return rule ?? throw new ScheduleRuleNotFoundException(ruleId, groupId);
    }

    public async Task CreateRuleAsync(Guid groupId, CreateGroupScheduleRuleRequest request)
    {
        if (groupId == Guid.Empty)
            throw new ParameterValidationException(nameof(groupId));

        var groupExists = await _context.Groups.AnyAsync(group => group.Id == groupId);
        if (!groupExists)
            throw new GroupNotFoundException(groupId);

        var teacherExists = await _context.Teachers.AnyAsync(teacher => teacher.Id == request.MainTeacherId);
        if (!teacherExists)
            throw new TeacherNotFoundException(request.MainTeacherId);

        var roomExists = await _context.Rooms.AnyAsync(room => room.Id == request.RoomId);
        if (!roomExists)
            throw new RoomNotFoundException(request.RoomId);

        await _groupService.EnsureTeacherInGroupAsync(request.MainTeacherId, groupId);

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireScheduleLocksAsync(
            teacherIds: [request.MainTeacherId],
            roomId: request.RoomId,
            groupId: groupId);

        await ValidateRuleConflictsAsync(
            ruleId: null,
            groupId: groupId,
            teacherId: request.MainTeacherId,
            roomId: request.RoomId,
            dayOfWeek: request.DayOfWeek,
            startTime: request.StartTime,
            duration: request.Duration,
            validFrom: request.ValidFrom,
            validTo: request.ValidTo);

        var rule = new GroupScheduleRule
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            Duration = request.Duration,
            RoomId = request.RoomId,
            MainTeacherId = request.MainTeacherId,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo
        };

        _context.GroupScheduleRules.Add(rule);

        var lessonsToCreate = new List<Lesson>();
        var currentDate = request.ValidFrom;

        while (currentDate <= request.ValidTo)
        {
            if (currentDate.DayOfWeek == request.DayOfWeek)
            {
                lessonsToCreate.Add(new Lesson
                {
                    Id = Guid.NewGuid(),
                    GroupId = groupId,
                    Date = currentDate,
                    StartTime = request.StartTime,
                    Duration = request.Duration,
                    RoomId = request.RoomId,
                    MainTeacherId = request.MainTeacherId,
                    ScheduleRuleId = rule.Id,
                    IsCancelled = false
                });
            }

            currentDate = currentDate.AddDays(1);
        }

        if (lessonsToCreate.Any())
        {
            _context.Lessons.AddRange(lessonsToCreate);
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task UpdateRuleAsync(Guid groupId, Guid ruleId, UpdateGroupScheduleRuleRequest request)
    {
        var rule = await _context.GroupScheduleRules
            .FirstOrDefaultAsync(rule => rule.Id == ruleId && rule.GroupId == groupId)
            ?? throw new ScheduleRuleNotFoundException(ruleId, groupId);

        var newDayOfWeek = request.DayOfWeek ?? rule.DayOfWeek;
        var newStartTime = request.StartTime ?? rule.StartTime;
        var newDuration = request.Duration ?? rule.Duration;

        var newRoomId = request.RoomId ?? rule.RoomId;

        var newTeacherId = request.MainTeacherId ?? rule.MainTeacherId;
        var newValidFrom = request.ValidFrom ?? rule.ValidFrom;
        var newValidTo = request.ValidTo ?? rule.ValidTo;

        if (request.MainTeacherId.HasValue)
        {
            var teacherExists = await _context.Teachers
                .AnyAsync(teacher => teacher.Id == request.MainTeacherId.Value);

            if (!teacherExists)
                throw new TeacherNotFoundException(request.MainTeacherId.Value);

            await _groupService.EnsureTeacherInGroupAsync(newTeacherId, groupId);
        }

        if (request.RoomId.HasValue)
        {
            if (request.RoomId.Value <= 0)
                throw new ParameterValidationException(nameof(request.RoomId));

            var roomExists = await _context.Rooms
                .AnyAsync(room => room.Id == request.RoomId.Value);

            if (!roomExists)
                throw new RoomNotFoundException(request.RoomId.Value);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireScheduleLocksAsync(
            teacherIds: [newTeacherId],
            roomId: newRoomId,
            groupId: groupId);

        await ValidateRuleConflictsAsync(
            ruleId: rule.Id,
            groupId: groupId,
            teacherId: newTeacherId,
            roomId: newRoomId,
            dayOfWeek: newDayOfWeek,
            startTime: newStartTime,
            duration: newDuration,
            validFrom: newValidFrom,
            validTo: newValidTo);

        rule.DayOfWeek = newDayOfWeek;
        rule.StartTime = newStartTime;
        rule.Duration = newDuration;
        rule.RoomId = newRoomId;
        rule.MainTeacherId = newTeacherId;
        rule.ValidFrom = newValidFrom;
        rule.ValidTo = newValidTo;

        // Regenerate from today forward; past lessons are untouched. Use Baku
        // "today" so the boundary matches the local academic day, not UTC.
        await RegenerateFutureLessonsAsync(rule, BakuTimeConverter.Today);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task ChangeRuleFromDateForwardAsync(Guid groupId, Guid ruleId, ChangeRuleFromDateForwardRequest request)
    {
        var rule = await _context.GroupScheduleRules
            .FirstOrDefaultAsync(rule => rule.Id == ruleId && rule.GroupId == groupId)
            ?? throw new ScheduleRuleNotFoundException(ruleId, groupId);

        if (request.EffectiveFrom < rule.ValidFrom)
            throw new ParameterValidationException(nameof(request.EffectiveFrom));

        if (request.EffectiveFrom > rule.ValidTo)
            throw new ParameterValidationException(nameof(request.EffectiveFrom));

        var newStartTime = request.StartTime ?? rule.StartTime;
        var newDuration = request.Duration ?? rule.Duration;
        var newRoomId = request.RoomId <= 0 ? rule.RoomId : request.RoomId;
        var newTeacherId = request.MainTeacherId ?? rule.MainTeacherId;

        if (request.MainTeacherId.HasValue)
        {
            var teacherExists = await _context.Teachers.AnyAsync(teacher => teacher.Id == request.MainTeacherId.Value);
            if (!teacherExists)
                throw new TeacherNotFoundException(request.MainTeacherId.Value);

            await _groupService.EnsureTeacherInGroupAsync(newTeacherId, groupId);
        }

        if (request.RoomId > 0)
        {
            var roomExists = await _context.Rooms.AnyAsync(room => room.Id == request.RoomId);
            if (!roomExists)
                throw new RoomNotFoundException(request.RoomId);
        }

        var originalValidTo = rule.ValidTo;
        var oldValidTo = request.EffectiveFrom.AddDays(-1);

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireScheduleLocksAsync(
            teacherIds: [newTeacherId],
            roomId: newRoomId,
            groupId: groupId);

        await ValidateRuleConflictsAsync(
            ruleId: null,
            groupId: groupId,
            teacherId: newTeacherId,
            roomId: newRoomId,
            dayOfWeek: rule.DayOfWeek,
            startTime: newStartTime,
            duration: newDuration,
            validFrom: request.EffectiveFrom,
            validTo: originalValidTo);

        rule.ValidTo = oldValidTo;

        var newRule = new GroupScheduleRule
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            DayOfWeek = rule.DayOfWeek,
            StartTime = newStartTime,
            Duration = newDuration,
            RoomId = newRoomId,
            MainTeacherId = newTeacherId,
            ValidFrom = request.EffectiveFrom,
            ValidTo = originalValidTo
        };

        _context.GroupScheduleRules.Add(newRule);

        // The old rule no longer owns lessons from EffectiveFrom onward: drop its
        // unattended future lessons (attended ones are kept, detached via FK SetNull intent).
        var oldFutureLessons = await _context.Lessons
            .Include(lesson => lesson.Attendances)
            .Where(lesson => lesson.ScheduleRuleId == rule.Id && lesson.Date >= request.EffectiveFrom)
            .ToListAsync();

        _context.Lessons.RemoveRange(oldFutureLessons.Where(lesson => !lesson.Attendances.Any()));

        // Generate the new rule's lessons from EffectiveFrom forward.
        await RegenerateFutureLessonsAsync(newRule, request.EffectiveFrom);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task DeleteRuleAsync(Guid groupId, Guid ruleId)
    {
        var rule = await _context.GroupScheduleRules
            .FirstOrDefaultAsync(rule => rule.Id == ruleId && rule.GroupId == groupId);

        if (rule is null)
            return;

        // Remove future unattended lessons; attended ones survive and become manual
        // (ScheduleRuleId set to null by the FK SetNull behavior when the rule is removed).
        var today = BakuTimeConverter.Today;
        var futureLessons = await _context.Lessons
            .Include(lesson => lesson.Attendances)
            .Where(lesson => lesson.ScheduleRuleId == rule.Id && lesson.Date >= today)
            .ToListAsync();

        _context.Lessons.RemoveRange(futureLessons.Where(lesson => !lesson.Attendances.Any()));

        _context.GroupScheduleRules.Remove(rule);
        await _context.SaveChangesAsync();
    }

    private async Task RegenerateFutureLessonsAsync(GroupScheduleRule rule, DateOnly fromDate)
    {
        var futureLessons = await _context.Lessons
            .Include(lesson => lesson.Attendances)
            .Where(lesson => lesson.ScheduleRuleId == rule.Id && lesson.Date >= fromDate)
            .ToListAsync();

        var withAttendance = futureLessons.Where(lesson => lesson.Attendances.Any()).ToList();
        var withoutAttendance = futureLessons.Where(lesson => !lesson.Attendances.Any()).ToList();

        // Auto-generated lessons with no attendance are safe to drop and recreate.
        _context.Lessons.RemoveRange(withoutAttendance);

        // Lessons that already have attendance are updated in place to preserve those records.
        foreach (var lesson in withAttendance)
        {
            lesson.StartTime = rule.StartTime;
            lesson.Duration = rule.Duration;
            lesson.RoomId = rule.RoomId;
            lesson.MainTeacherId = rule.MainTeacherId;
            // Preserve: Date, SubstituteTeacherId, IsCancelled, Topic, Note
        }

        var existingDates = withAttendance.Select(lesson => lesson.Date).ToHashSet();
        var newLessons = new List<Lesson>();
        var current = fromDate;

        while (current <= rule.ValidTo)
        {
            if (current.DayOfWeek == rule.DayOfWeek && !existingDates.Contains(current))
            {
                newLessons.Add(new Lesson
                {
                    Id = Guid.NewGuid(),
                    GroupId = rule.GroupId,
                    Date = current,
                    StartTime = rule.StartTime,
                    Duration = rule.Duration,
                    RoomId = rule.RoomId,
                    MainTeacherId = rule.MainTeacherId,
                    ScheduleRuleId = rule.Id,
                    IsCancelled = false
                });
            }

            current = current.AddDays(1);
        }

        _context.Lessons.AddRange(newLessons);
    }

    private async Task ValidateRuleConflictsAsync(Guid? ruleId, Guid groupId, Guid teacherId, int roomId, DayOfWeek dayOfWeek, TimeSpan startTime, TimeSpan duration, DateOnly validFrom, DateOnly validTo)
    {
        var endTime = startTime + duration;

        bool teacherConflict = await _context.GroupScheduleRules
            .Where(rule => rule.Id != ruleId &&
                        rule.MainTeacherId == teacherId &&
                        rule.DayOfWeek == dayOfWeek &&
                        rule.ValidFrom <= validTo &&
                        validFrom <= rule.ValidTo &&
                        rule.StartTime < endTime &&
                        startTime < rule.StartTime + rule.Duration)
            .AnyAsync();

        if (teacherConflict)
            throw new TeacherScheduleConflictException(teacherId);

        bool roomConflict = await _context.GroupScheduleRules
            .Where(rule => rule.Id != ruleId &&
                        rule.RoomId == roomId &&
                        rule.DayOfWeek == dayOfWeek &&
                        rule.ValidFrom <= validTo &&
                        validFrom <= rule.ValidTo &&
                        rule.StartTime < endTime &&
                        startTime < rule.StartTime + rule.Duration)
            .AnyAsync();

        if (roomConflict)
            throw new RoomScheduleConflictException();

        bool groupConflict = await _context.GroupScheduleRules
            .Where(rule => rule.Id != ruleId &&
                        rule.GroupId == groupId &&
                        rule.DayOfWeek == dayOfWeek &&
                        rule.ValidFrom <= validTo &&
                        validFrom <= rule.ValidTo &&
                        rule.StartTime < endTime &&
                        startTime < rule.StartTime + rule.Duration)
            .AnyAsync();

        if (groupConflict)
            throw new GroupScheduleConflictException(groupId);
    }

}