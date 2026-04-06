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

        return room is null ? throw new RoomNotFoundException(roomId) : room;
    }

    public async Task<int> CreateRoomAsync(CreateRoomRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ParameterValidationException(nameof(request.Name));

        var exists = await _context.Rooms
            .AnyAsync(room => room.Name == request.Name);

        if (exists)
            throw new ParameterValidationException("Bu adda otaq artıq mövcuddur.");

        var room = new Room(request.Name);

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
}