using System.Net.Http.Json;
using System.Text.Json;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Responses;

namespace LMS.Client.ApiClients;

public class StudentTrackApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public StudentTrackApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
    }

    public async Task<StudentTrackEnrollmentModel[]> GetStudentTracksAsync(Guid studentId)
    {
        var response = await _http.GetAsync($"/Api/V1.0/Students/{studentId}/Tracks");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentTrackEnrollmentModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    // Self-scoped roadmap for the logged-in student (student id resolved server-side from
    // the JWT). Used by the student-facing Roadmap page.
    public async Task<StudentTrackEnrollmentModel[]> GetMyTracksAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/Students/Me/Tracks");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentTrackEnrollmentModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task EnrollAsync(Guid studentId, Guid trackId)
    {
        var response = await _http.PostAsync($"/Api/V1.0/Students/{studentId}/Tracks/{trackId}:Enroll", null);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UnenrollAsync(Guid studentId, Guid trackId)
    {
        var response = await _http.DeleteAsync($"/Api/V1.0/Students/{studentId}/Tracks/{trackId}:Unenroll");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}
