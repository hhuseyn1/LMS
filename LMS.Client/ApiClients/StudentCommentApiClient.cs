using System.Net.Http.Json;
using System.Text.Json;
using LMS.Client.Services;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Client.ApiClients;

public class StudentCommentApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _jsonOptions;

    public StudentCommentApiClient(HttpClient http)
    {
        _http = http;
        _jsonOptions = new JsonSerializerOptions();
        _jsonOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<StudentCommentModel[]> GetCommentsAsync(Guid studentId)
    {
        var response = await _http.GetAsync($"/Api/V1.0/Students/{studentId}/Comments");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_jsonOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentCommentModel[]>(_jsonOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<StudentCommentModel> AddCommentAsync(Guid studentId, CreateStudentCommentRequest request)
    {
        var response = await _http.PostAsJsonAsync($"/Api/V1.0/Students/{studentId}/Comments", request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_jsonOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentCommentModel>(_jsonOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<StudentCommentModel[]> GetMyCommentsAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/Me/Comments");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_jsonOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentCommentModel[]>(_jsonOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }
}
