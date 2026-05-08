using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class RoomService(ApplicationDbContext context) : IRoomService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<RoomModel[]> GetRoomsAsync()
    {
        return await _context.Rooms
            .AsNoTracking()
            .OrderBy(room => room.Name)
            .Select(room => room.MapToModel())
            .ToArrayAsync();
    }

    public async Task<RoomModel> GetRoomByIdAsync(int roomId)
    {
        var room = await _context.Rooms
            .AsNoTracking()
            .Where(room => room.Id == roomId)
            .Select(room => room.MapToModel())
            .FirstOrDefaultAsync();

        return room ?? throw new RoomNotFoundException(roomId);
    }

    public async Task<int> CreateRoomAsync(CreateRoomRequest request)
    {
        var exists = await _context.Rooms
            .AnyAsync(room => room.Name == request.Name);

        if (exists)
            throw new ParameterValidationException("A room with this name already exists.");

        var room = new Room(request.Name!);

        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        return room.Id;
    }

    public async Task UpdateRoomAsync(int roomId, UpdateRoomRequest request)
    {
        var room = await _context.Rooms
            .FirstOrDefaultAsync(room => room.Id == roomId)
            ?? throw new RoomNotFoundException(roomId);

        if (!string.IsNullOrWhiteSpace(request.Name))
            room.Name = request.Name;

        if (request.IsAvailable.HasValue)
            room.IsAvailable = request.IsAvailable.Value;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteRoomAsync(int roomId)
    {
        var room = await _context.Rooms
            .FirstOrDefaultAsync(room => room.Id == roomId);

        if (room is null)
            return;

        _context.Rooms.Remove(room);
        await _context.SaveChangesAsync();
    }

    public async Task<RoomAvailabilityModel[]> GetRoomsAvailabilityAsync(
        RoomAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        var date = request.Date;
        var startTime = request.StartTime;
        var duration = TimeSpan.FromMinutes(request.DurationMinutes);
        var endTime = startTime + duration;

        var rooms = await _context.Rooms
            .AsNoTracking()
            .Where(room => room.IsAvailable)
            .OrderBy(room => room.Name)
            .Select(room => new { room.Id, room.Name })
            .ToArrayAsync(cancellationToken);

        var conflicts = await _context.Lessons
            .AsNoTracking()
            .Where(lesson => lesson.Date == date && !lesson.IsCancelled)
            .Where(lesson => lesson.StartTime < endTime
                          && startTime < lesson.StartTime + lesson.Duration)
            .Select(lesson => new
            {
                lesson.RoomId,
                lesson.StartTime,
                lesson.Duration,
                GroupName = lesson.Group.Name,
            })
            .ToArrayAsync(cancellationToken);

        var conflictByRoom = conflicts
            .GroupBy(conflict => conflict.RoomId)
            .ToDictionary(
                grouping => grouping.Key,
                grouping => grouping.OrderBy(conflict => conflict.StartTime).First());

        return rooms
            .Select(room => conflictByRoom.TryGetValue(room.Id, out var conflict)
                ? new RoomAvailabilityModel
                {
                    RoomId = room.Id,
                    RoomName = room.Name,
                    IsAvailable = false,
                    ConflictReason = $"Booked {conflict.StartTime:hh\\:mm}\u2013{conflict.StartTime + conflict.Duration:hh\\:mm} by {conflict.GroupName}",
                }
                : new RoomAvailabilityModel
                {
                    RoomId = room.Id,
                    RoomName = room.Name,
                    IsAvailable = true,
                })
            .ToArray();
    }
}