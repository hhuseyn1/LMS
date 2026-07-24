using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Web;
using LMS.Admin.Services;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Admin.ApiClients;

public class StudentApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public StudentApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
    }

    public async Task<Page<StudentModel>> GetStudentsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool? isDescending = null, Guid? facultyId = null)
    {
        var sb = new StringBuilder("/Api/V1.0/Students");
        sb.Append($"?skip={skip}&take={take}");

        if (!string.IsNullOrWhiteSpace(filterBy))
            sb.Append($"&filterBy={HttpUtility.UrlEncode(filterBy)}");

        if (!string.IsNullOrWhiteSpace(filterValue))
            sb.Append($"&filterValue={HttpUtility.UrlEncode(filterValue)}");

        if (!string.IsNullOrWhiteSpace(orderBy))
            sb.Append($"&orderBy={HttpUtility.UrlEncode(orderBy)}");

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

        return await response.Content.ReadFromJsonAsync<Page<StudentModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<StudentRankingModel[]> GetGroupRankingAsync(Guid groupId)
    {
        var response = await _http.GetAsync($"/Api/V1.0/Students/Rankings/Group/{groupId}");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentRankingModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<StudentRankingModel[]> GetFacultyRankingAsync(Guid facultyId)
    {
        var response = await _http.GetAsync($"/Api/V1.0/Students/Rankings/Faculty/{facultyId}");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentRankingModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<MyRankingModel> GetMyRankingAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/Students/Me/Rankings");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<MyRankingModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<StudentRankingModel[]> GetMyGroupRankingAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/Students/Me/Rankings/Group");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentRankingModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<StudentRankingModel[]> GetMyFacultyRankingAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/Students/Me/Rankings/Faculty");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentRankingModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<PointsHistoryItemModel[]> GetMyPointsHistoryAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/Students/Me/PointsHistory");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<PointsHistoryItemModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<StudentWatchlistItemModel>> GetWatchlistAsync(Guid? groupId = null, int skip = 0, int take = 15)
    {
        var uri = $"/Api/V1.0/Students/Watchlist?skip={skip}&take={take}";
        if (groupId.HasValue)
            uri += $"&groupId={groupId.Value}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<StudentWatchlistItemModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<StudentWatchlistItemModel>> GetTeacherWatchlistAsync(int skip = 0, int take = 15)
    {
        var response = await _http.GetAsync($"/Api/V1.0/Students/Watchlist/MyStudents?skip={skip}&take={take}");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<StudentWatchlistItemModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<StudentModel[]> GetMyStudentsAsync()
    {
        const string uri = "/Api/V1.0/Students/MyStudents";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<StudentModel> GetStudentByIdAsync(Guid studentId)
    {
        var uri = $"/Api/V1.0/Students/{studentId}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<StudentModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task CreateStudentAsync(CreateStudentRequest request)
    {
        var uri = "/Api/V1.0/Students";

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);

            // 410 Gone => the email belongs to a soft-deleted student; offer reactivation.
            if (response.StatusCode == HttpStatusCode.Gone)
                throw new StudentDeletedException(error?.Message ?? "This email belongs to a deleted student.");

            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task ReactivateStudentAsync(string email)
    {
        var uri = "/Api/V1.0/Students:Reactivate";

        var response = await _http.PostAsJsonAsync(uri, new ReactivateStudentRequest { Email = email }, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateStudentAsync(Guid studentId, UpdateStudentRequest request)
    {
        var uri = $"/Api/V1.0/Students/{studentId}";

        var response = await _http.PutAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteStudentAsync(Guid studentId, bool cancelPendingPayments = false, string? reason = null)
    {
        var sb = new StringBuilder($"/Api/V1.0/Students/{studentId}");

        if (cancelPendingPayments)
        {
            sb.Append($"?cancelPendingPayments=true");
            if (!string.IsNullOrWhiteSpace(reason))
                sb.Append($"&reason={HttpUtility.UrlEncode(reason)}");
        }

        var response = await _http.DeleteAsync(sb.ToString());

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);

            // 409 Conflict on delete => student has pending (unpaid) payments and no override
            // was supplied; surface a typed signal so the UI can prompt for a reason.
            if (response.StatusCode == HttpStatusCode.Conflict)
                throw new PendingPaymentsException(error?.Message ?? "This student has pending payments.");

            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task AssignToGroupAsync(Guid studentId, Guid groupId)
    {
        var uri = $"/Api/V1.0/Students/{studentId}/Groups/{groupId}:Assign";

        var response = await _http.PostAsync(uri, null);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task RemoveFromGroupAsync(Guid studentId)
    {
        var uri = $"/Api/V1.0/Students/{studentId}/Groups:Remove";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task RecordGraduationAsync(Guid studentId)
    {
        var uri = $"/Api/V1.0/Students/{studentId}/Graduation";

        var response = await _http.PostAsync(uri, null);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<GroupHistoryItemModel[]> GetGroupHistoryAsync(Guid studentId)
    {
        var uri = $"/Api/V1.0/Students/{studentId}/GroupHistory";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<GroupHistoryItemModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<GraduationSnapshotModel?> GetGraduationSnapshotAsync(Guid studentId)
    {
        var uri = $"/Api/V1.0/Students/{studentId}/GraduationSnapshot";
        return await GetGraduationSnapshotCoreAsync(uri);
    }

    public async Task<GraduationSnapshotModel?> GetMyGraduationSnapshotAsync()
    {
        return await GetGraduationSnapshotCoreAsync("/Api/V1.0/Students/Me/GraduationSnapshot");
    }

    // A 404 means the student has not graduated yet — a normal "no certificate" state, so it is
    // surfaced as null rather than an exception.
    private async Task<GraduationSnapshotModel?> GetGraduationSnapshotCoreAsync(string uri)
    {
        var response = await _http.GetAsync(uri);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<GraduationSnapshotModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<byte[]> DownloadTranscriptAsync(Guid studentId)
    {
        var uri = $"/Api/V1.0/Students/{studentId}/Transcript.pdf";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadAsByteArrayAsync();
    }
}
