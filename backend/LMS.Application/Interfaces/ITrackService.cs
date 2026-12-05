using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface ITrackService
{
    Task<TrackModel[]> GetTracksAsync();
    Task<TrackModel> GetTrackByIdAsync(Guid trackId);
    Task CreateTrackAsync(CreateTrackRequest request);
    Task UpdateTrackAsync(Guid trackId, UpdateTrackRequest request);
    Task DeleteTrackAsync(Guid trackId);
}
