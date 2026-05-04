using LMS.Application.Helpers;
using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class ManagerExtensions
{
    public static ManagerModel MapToModel(this Manager manager) => new()
    {
        Id = manager.Id,
        Name = manager.Name,
        Surname = manager.Surname,
        Patronymic = manager.Patronymic ?? "",
        Email = manager.Email,
        PhoneNumber = manager.PhoneNumber ?? "",
        Created = BakuTimeConverter.ToBaku(manager.Created),
    };
}
