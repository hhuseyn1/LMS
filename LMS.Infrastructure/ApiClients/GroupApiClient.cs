using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Web;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using LMS.Infrastructure.Services;

namespace LMS.Infrastructure.ApiClients;

public class GroupApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public GroupApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
        _serializerOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<Page<GroupModel>> GetGroupsAsync(int skip, int take, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool? isDescending = null)
    {
        var sb = new StringBuilder("/Api/V1.0/Groups");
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
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<GroupModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<GroupModel> GetGroupByIdAsync(Guid groupId)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<GroupModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<GroupModel> GetGroupByStudentIdAsync()
    {
        var uri = "/Api/V1.0/Groups/Student";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<GroupModel>(_serializerOptions)
           ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<GroupModel>> GetTeacherGroupsAsync(int skip = 0, int take = 15)
    {
        var uri = $"/Api/V1.0/Groups/Teacher?skip={skip}&take={take}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<GroupModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<GroupModel> GetTeacherGroupByIdAsync(Guid groupId)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}/Teacher";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<GroupModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<StudentModel>> GetTeacherGroupStudentsAsync(Guid groupId, int skip = 0, int take = 15, string? search = null, string? orderBy = null, bool? isDescending = null)
    {
        var sb = new StringBuilder($"/Api/V1.0/Groups/{groupId}/Students");
        sb.Append($"?skip={skip}&take={take}");

        if (!string.IsNullOrWhiteSpace(search))
            sb.Append($"&search={HttpUtility.UrlEncode(search)}");

        if (!string.IsNullOrWhiteSpace(orderBy))
            sb.Append($"&orderBy={HttpUtility.UrlEncode(orderBy)}");

        if (isDescending.HasValue)
            sb.Append($"&isDescending={isDescending}");

        var response = await _http.GetAsync(sb.ToString());

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<StudentModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task CreateGroupAsync(CreateGroupRequest request)
    {
        var uri = "/Api/V1.0/Groups";

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateGroupAsync(Guid groupId, UpdateGroupRequest request)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}";

        var response = await _http.PutAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteGroupAsync(Guid groupId)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task AddTeacherToGroupAsync(Guid groupId, Guid teacherId)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}/Teachers/{teacherId}";

        var response = await _http.PostAsync(uri, null);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task RemoveTeacherFromGroupAsync(Guid groupId, Guid teacherId)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}/Teachers/{teacherId}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}