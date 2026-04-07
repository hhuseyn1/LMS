using System.Net.Http.Json;
using System.Text.Json;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using LMS.Infrastructure.Services;

namespace LMS.Infrastructure.ApiClients;

public class AttendanceApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public AttendanceApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
        _serializerOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<TeacherLessonCardModel[]> GetLessonsByDateAsync(Guid teacherId, DateOnly date)
    {
        var uri = $"/Api/V1.0/Attendance/Teacher/{teacherId}/Lessons?date={date:yyyy-MM-dd}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<TeacherLessonCardModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<LessonAttendanceDetailsModel> GetLessonDetailsAsync(Guid lessonId)
    {
        var uri = $"/Api/V1.0/Attendance/Lesson/{lessonId}/Details";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<LessonAttendanceDetailsModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task UpdateLessonTopicAsync(Guid lessonId, string topic)
    {
        var uri = $"/Api/V1.0/Attendance/Lesson/{lessonId}/Topic";

        var response = await _http.PutAsJsonAsync(uri, new UpdateLessonTopicRequest { Topic = topic }, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateSubstituteTeacherAsync(Guid lessonId, Guid? substituteTeacherId)
    {
        var uri = $"/Api/V1.0/Attendance/Lesson/{lessonId}/Substitute";

        var response = await _http.PutAsJsonAsync(uri,
            new UpdateSubstituteTeacherRequest { SubstituteTeacherId = substituteTeacherId },
            _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateStudentAttendanceAsync(Guid lessonId, Guid studentId, UpdateStudentAttendanceRequest request)
    {
        var uri = $"/Api/V1.0/Attendance/Lesson/{lessonId}/Student/{studentId}";

        var response = await _http.PutAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<StudentAttendanceHistoryItemModel[]> GetStudentAttendanceHistoryAsync(Guid studentId)
    {
        var uri = $"/Api/V1.0/Attendance/Student/{studentId}/History";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentAttendanceHistoryItemModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }
}

