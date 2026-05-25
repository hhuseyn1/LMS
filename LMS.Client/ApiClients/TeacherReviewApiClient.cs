using System.Net.Http.Json;
using System.Text.Json;
using LMS.Client.Services;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Client.ApiClients;

public class TeacherReviewApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _jsonOptions;

    public TeacherReviewApiClient(HttpClient http)
    {
        _http = http;
        _jsonOptions = new JsonSerializerOptions();
        _jsonOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<PendingReviewModel[]> GetPendingAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/TeacherReviews/Pending");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_jsonOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<PendingReviewModel[]>(_jsonOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task SubmitAsync(SubmitTeacherReviewRequest request)
    {
        var response = await _http.PostAsJsonAsync("/Api/V1.0/TeacherReviews", request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_jsonOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<TeacherReviewModel[]> GetAllAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/TeacherReviews");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_jsonOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<TeacherReviewModel[]>(_jsonOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<TeacherRatingModel[]> GetRatingsAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/TeacherReviews/Ratings");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_jsonOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<TeacherRatingModel[]>(_jsonOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }
}
