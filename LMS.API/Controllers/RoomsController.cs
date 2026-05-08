using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Rooms")]
[Authorize(Roles = "Admin,Manager")]
public class RoomsController(IRoomService roomService) : BaseApiController
{
    private readonly IRoomService _roomService = roomService;

    [HttpGet]
    public async Task<RoomModel[]> GetRooms()
    {
        return await _roomService.GetRoomsAsync();
    }

    [HttpGet("availability")]
    public async Task<RoomAvailabilityModel[]> GetRoomsAvailability(
        [FromQuery] RoomAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        return await _roomService.GetRoomsAvailabilityAsync(request, cancellationToken);
    }

    [HttpGet("{roomId}")]
    public async Task<RoomModel> GetRoom(int roomId)
    {
        return await _roomService.GetRoomByIdAsync(roomId);
    }

    [HttpPost]
    public async Task CreateRoom([FromBody] CreateRoomRequest request)
    {
        await _roomService.CreateRoomAsync(request);
    }

    [HttpPut("{roomId}")]
    public async Task UpdateRoom(int roomId, [FromBody] UpdateRoomRequest request)
    {
        await _roomService.UpdateRoomAsync(roomId, request);
    }

    [HttpDelete("{roomId}")]
    public async Task DeleteRoom(int roomId)
    {
        await _roomService.DeleteRoomAsync(roomId);
    }
}