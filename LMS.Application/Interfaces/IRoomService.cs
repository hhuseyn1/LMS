using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IRoomService
{
    Task<RoomModel[]> GetRoomsAsync();
    Task<RoomModel> GetRoomByIdAsync(int roomId);
    Task<int> CreateRoomAsync(CreateRoomRequest request);
    Task UpdateRoomAsync(int roomId, UpdateRoomRequest request);
    Task DeleteRoomAsync(int roomId);
    Task<RoomAvailabilityModel[]> GetRoomsAvailabilityAsync(
        RoomAvailabilityRequest request,
        CancellationToken cancellationToken);
}
