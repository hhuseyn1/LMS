using System.Net.Http.Json;
using System.Text.Json;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Client.ApiClients;

public class CourseApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public CourseApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
    }

    public async Task<CourseModel[]> GetCoursesAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/Courses");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<CourseModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<CourseModel> GetCourseByIdAsync(Guid courseId)
    {
        var response = await _http.GetAsync($"/Api/V1.0/Courses/{courseId}");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<CourseModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task CreateCourseAsync(CreateCourseRequest request)
    {
        var response = await _http.PostAsJsonAsync("/Api/V1.0/Courses", request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateCourseAsync(Guid courseId, UpdateCourseRequest request)
    {
        var response = await _http.PutAsJsonAsync($"/Api/V1.0/Courses/{courseId}", request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteCourseAsync(Guid courseId)
    {
        var response = await _http.DeleteAsync($"/Api/V1.0/Courses/{courseId}");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}
