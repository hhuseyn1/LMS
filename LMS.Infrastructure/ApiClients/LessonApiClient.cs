using System.Net.Http.Json;
using System.Text.Json;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using LMS.Infrastructure.Services;

namespace LMS.Infrastructure.ApiClients;

public class LessonApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public LessonApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
        _serializerOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<LessonModel[]> GetLessonsForGroupAsync(Guid groupId, DateOnly from, DateOnly to)
    {
        var uri = $"/Api/V1.0/Lessons/Group/{groupId}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<LessonModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<LessonModel[]> GetLessonsForStudentAsync(Guid studentId, DateOnly from, DateOnly to)
    {
        var uri = $"/Api/V1.0/Lessons/Student/{studentId}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<LessonModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<LessonModel[]> GetLessonsForTeacherAsync(Guid teacherId, DateOnly from, DateOnly to)
    {
        var uri = $"/Api/V1.0/Lessons/Teacher/{teacherId}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<LessonModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task AssignSubstituteAsync(Guid lessonId, Guid? substituteTeacherId)
    {
        var uri = $"/Api/V1.0/Lessons/{lessonId}/Substitute";

        var response = await _http.PatchAsJsonAsync(uri, new AssignSubstituteRequest { SubstituteTeacherId = substituteTeacherId }, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task OverrideLessonAsync(OverrideLessonRequest request)
    {
        var uri = "/Api/V1.0/Lessons/Override";

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}