using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Tracks")]
[Authorize]
public class TracksController(ITrackService trackService) : BaseApiController
{
    private readonly ITrackService _trackService = trackService;

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<TrackModel[]> GetTracksAsync()
    {
        return await _trackService.GetTracksAsync();
    }

    [HttpGet("{trackId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<TrackModel> GetTrackByIdAsync(Guid trackId)
    {
        return await _trackService.GetTrackByIdAsync(trackId);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task CreateTrackAsync(CreateTrackRequest request)
    {
        await _trackService.CreateTrackAsync(request);
    }

    [HttpPut("{trackId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task UpdateTrackAsync(Guid trackId, UpdateTrackRequest request)
    {
        await _trackService.UpdateTrackAsync(trackId, request);
    }

    [HttpDelete("{trackId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteTrackAsync(Guid trackId)
    {
        await _trackService.DeleteTrackAsync(trackId);
    }
}
