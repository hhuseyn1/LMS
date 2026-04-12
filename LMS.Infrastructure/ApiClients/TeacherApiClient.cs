using System.Net.Http.Json;
using System.Text;
using System.Web;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Infrastructure.ApiClients;

public class TeacherApiClient(HttpClient http)
{
    private readonly HttpClient _http = http;

    public async Task<Page<TeacherModel>> GetTeachersAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool? isDescending = null)
    {
        var sb = new StringBuilder("/Api/V1.0/Teachers");
        sb.Append($"?skip={skip}&take={take}");

        if (!string.IsNullOrWhiteSpace(filterBy))
            sb.Append($"&filterBy={HttpUtility.UrlEncode(filterBy)}");

        if (!string.IsNullOrWhiteSpace(filterValue))
            sb.Append($"&filterValue={HttpUtility.UrlEncode(filterValue)}");

        if (!string.IsNullOrWhiteSpace(orderBy))
            sb.Append($"&orderBy={HttpUtility.UrlEncode(orderBy)}");

        if (isDescending.HasValue)
            sb.Append($"&isDescending={isDescending}");

        var uri = sb.ToString();

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<TeacherModel>>()
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<TeacherModel> GetTeacherByIdAsync(Guid teacherId)
    {
        var uri = $"/Api/V1.0/Teachers/{teacherId}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<TeacherModel>()
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task CreateTeacherAsync(CreateTeacherRequest request)
    {
        var uri = "/Api/V1.0/Teachers";

        var response = await _http.PostAsJsonAsync(uri, request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateTeacherAsync(Guid teacherId, UpdateTeacherRequest request)
    {
        var uri = $"/Api/V1.0/Teachers/{teacherId}";

        var response = await _http.PutAsJsonAsync(uri, request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateProfileAsync(UpdateTeacherProfileRequest request)
    {
        const string uri = "/Api/V1.0/Teachers/Profile";

        var response = await _http.PatchAsJsonAsync(uri, request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteTeacherAsync(Guid teacherId)
    {
        var uri = $"/Api/V1.0/Teachers/{teacherId}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            throw new ApiRequestException(error?.Message);
        }
    }
}