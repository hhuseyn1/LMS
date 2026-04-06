using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class GroupScheduleService(ApplicationDbContext context) : IGroupScheduleService
{
    private readonly ApplicationDbContext _context = context;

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
        ValidateCreateRequest(groupId, request);

        var groupExists = await _context.Groups.AnyAsync(group => group.Id == groupId);
        if (!groupExists)
            throw new GroupNotFoundException(groupId);

        var teacherExists = await _context.Teachers.AnyAsync(teacher => teacher.Id == request.MainTeacherId);
        if (!teacherExists)
            throw new TeacherNotFoundException(request.MainTeacherId);

        await EnsureTeacherInGroupAsync(groupId, request.MainTeacherId);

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

            await EnsureTeacherInGroupAsync(groupId, newTeacherId);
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

        await _context.SaveChangesAsync();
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

            await EnsureTeacherInGroupAsync(groupId, newTeacherId);
        }

        if (request.RoomId > 0)
        {
            var roomExists = await _context.Rooms.AnyAsync(room => room.Id == request.RoomId);
            if (!roomExists)
                throw new RoomNotFoundException(request.RoomId);
        }

        var originalValidTo = rule.ValidTo;
        var oldValidTo = request.EffectiveFrom.AddDays(-1);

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
        await _context.SaveChangesAsync();
    }

    public async Task DeleteRuleAsync(Guid groupId, Guid ruleId)
    {
        var rule = await _context.GroupScheduleRules
            .FirstOrDefaultAsync(rule => rule.Id == ruleId && rule.GroupId == groupId);

        if (rule is null)
            return;

        _context.GroupScheduleRules.Remove(rule);
        await _context.SaveChangesAsync();
    }

    private async Task EnsureTeacherInGroupAsync(Guid groupId, Guid teacherId)
    {
        bool alreadyInGroup = await _context.Groups
            .Where(group => group.Id == groupId)
            .SelectMany(group => group.Teachers)
            .AnyAsync(teacher => teacher.Id == teacherId);

        if (alreadyInGroup)
            return;

        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId)
                    ?? throw new GroupNotFoundException(groupId);

        var teacher = await _context.Teachers
            .Include(teacher => teacher.MyGroups)
            .FirstOrDefaultAsync(teacher => teacher.Id == teacherId)
            ?? throw new TeacherNotFoundException(teacherId);

        teacher.MyGroups.Add(group);
    }

    private static void ValidateCreateRequest(Guid groupId, CreateGroupScheduleRuleRequest request)
    {
        if (groupId == Guid.Empty)
            throw new ParameterValidationException(nameof(groupId));

        if (request.MainTeacherId == Guid.Empty)
            throw new ParameterValidationException(nameof(request.MainTeacherId));

        if (request.RoomId <= 0)
            throw new ParameterValidationException(nameof(request.RoomId));

        if (request.Duration <= TimeSpan.Zero)
            throw new ParameterValidationException(nameof(request.Duration));

        if (request.ValidTo == default)
            throw new ParameterValidationException(nameof(request.ValidTo));

        if (request.ValidTo < request.ValidFrom)
            throw new ParameterValidationException(nameof(request.ValidTo));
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
            throw new RoomScheduleConflictException(roomId);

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