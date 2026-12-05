using LMS.Application.Helpers;
using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class TeacherExtensions
{
    public static TeacherModel MapToModel(this Teacher teacher) => new()
    {
        Id = teacher.Id,
        Name = teacher.Name,
        Surname = teacher.Surname,
        Patronymic = teacher.Patronymic,
        Email = teacher.Email,
        PhoneNumber = teacher.PhoneNumber,
        Created = BakuTimeConverter.ToBaku(teacher.Created),
    };
}
