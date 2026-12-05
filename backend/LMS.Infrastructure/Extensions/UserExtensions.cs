using LMS.Application.Helpers;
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
        Role = user.Role,
        Disabled = BakuTimeConverter.ToBaku(user.Disabled),
        IsFrozen = user is Student s && s.IsFrozen,
        IsOnAcademicLeave = user is Student st && st.IsOnAcademicLeave,
    };

    public static UserProfileModel MapToProfileModel(this User user)
    {
        var profile = new UserProfileModel
        {
            Id = user.Id,
            Name = user.Name,
            Surname = user.Surname,
            Patronymic = user.Patronymic,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            PhotoUrl = user.PhotoUrl,
            Role = user.Role,
            Disabled = BakuTimeConverter.ToBaku(user.Disabled),
        };

        switch (user)
        {
            case Student student:
                profile.GroupId = student.GroupId;
                profile.GroupName = student.Group?.Name;
                break;

            case Teacher teacher:
                profile.TeachingGroups = teacher.MyGroups?
                    .Select(group => new GroupShortModel
                    {
                        Id = group.Id,
                        Name = group.Name,
                    })
                    .ToList() ?? [];
                break;
        }

        return profile;
    }
}
