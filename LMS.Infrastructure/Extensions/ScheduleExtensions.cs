using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class ScheduleExtensions
{
    public static GroupScheduleRuleModel MapToModel(this GroupScheduleRule r) => new()
    {
        Id = r.Id,
        GroupId = r.GroupId,
        DayOfWeek = r.DayOfWeek,
        StartTime = r.StartTime,
        Duration = r.Duration,
        RoomId = r.RoomId,
        RoomName = r.Room?.Name,
        MainTeacherId = r.MainTeacherId,
        MainTeacherName = $"{r.MainTeacher?.Name ?? ""} {r.MainTeacher?.Surname ?? ""}".Trim(),
        ValidFrom = r.ValidFrom,
        ValidTo = r.ValidTo
    };
}