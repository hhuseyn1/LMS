using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class UserExtensions
{
    public static UserModel MapToModel(this User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Surname = user.Surname,
        Patronymic = user.Patronymic,
        PhotoUrl = user.PhotoUrl,
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        Password = user.Password,
        Role = user.Role,
        Disabled = user.Disabled
    };
}
