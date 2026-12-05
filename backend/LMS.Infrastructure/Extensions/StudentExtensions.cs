using LMS.Application.Helpers;
using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class StudentExtensions
{
    public static StudentModel MapToModel(this Student student) => new()
    {
        Id = student.Id,
        Name = student.Name,
        Surname = student.Surname,
        Patronymic = student.Patronymic ?? "",
        Email = student.Email,
        PhoneNumber = student.PhoneNumber ?? "",
        PhotoUrl = student.PhotoUrl ?? "",
        GroupId = student.GroupId,
        GroupName = student.Group?.Name,
        Created = BakuTimeConverter.ToBaku(student.Created),
        Disabled = BakuTimeConverter.ToBaku(student.Disabled),
        GraduatedAt = BakuTimeConverter.ToBaku(student.GraduatedAt),
        IsFrozen = student.IsFrozen,
        IsOnAcademicLeave = student.IsOnAcademicLeave,
        FacultyBasePrice = student.Group?.Faculty?.BasePrice,
    };
}
