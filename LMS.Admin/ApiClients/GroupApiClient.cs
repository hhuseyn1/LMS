using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LMS.Admin.Services;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Admin.ApiClients;

public class GroupApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public GroupApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
    }

    public async Task<Page<GroupModel>> GetGroupsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool? isDescending = null, Guid? facultyId = null)
    {
        var sb = new StringBuilder("/Api/V1.0/Groups");
        sb.Append($"?skip={skip}&take={take}");

        if (!string.IsNullOrWhiteSpace(filterBy))
            sb.Append($"&filterBy={Uri.EscapeDataString(filterBy)}");

        if (!string.IsNullOrWhiteSpace(filterValue))
            sb.Append($"&filterValue={Uri.EscapeDataString(filterValue)}");

        if (!string.IsNullOrWhiteSpace(orderBy))
            sb.Append($"&orderBy={Uri.EscapeDataString(orderBy)}");

        if (isDescending.HasValue)
            sb.Append($"&isDescending={isDescending}");

        if (facultyId.HasValue)
            sb.Append($"&facultyId={facultyId.Value}");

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

    public async Task<Page<GroupModel>> GetGroupsByTeacherIdAsync(Guid teacherId, int skip = 0, int take = 15)
    {
        var uri = $"/Api/V1.0/Groups/ByTeacher/{teacherId}?skip={skip}&take={take}";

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
            sb.Append($"&search={Uri.EscapeDataString(search)}");

        if (!string.IsNullOrWhiteSpace(orderBy))
            sb.Append($"&orderBy={Uri.EscapeDataString(orderBy)}");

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

    public async Task UpdateSettingsAsync(Guid groupId, UpdateGroupSettingsRequest request)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}/Settings";

        var json = JsonSerializer.Serialize(request, _serializerOptions);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _http.PatchAsync(uri, content);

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
