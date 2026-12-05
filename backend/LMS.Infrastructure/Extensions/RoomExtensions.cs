using LMS.Application.Helpers;
using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class RoomExtensions
{
    public static RoomModel MapToModel(this Room room) => new()
    {
        Id = room.Id,
        Name = room.Name,
        IsAvailable = room.IsAvailable,
        Created = BakuTimeConverter.ToBaku(room.Created),
    };
}
