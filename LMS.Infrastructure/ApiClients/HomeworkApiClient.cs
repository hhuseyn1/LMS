using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using LMS.Infrastructure.Services;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace LMS.Infrastructure.ApiClients;

public class HomeworkApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public HomeworkApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
        _serializerOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<Page<HomeworkModel>> GetAllHomeworksAsync(int skip = 0, int take = 15, Guid? groupId = null, Guid? lessonId = null, bool? activeOnly = null)
    {
        var sb = new StringBuilder("/Api/V1.0/Homeworks");
        sb.Append($"?skip={skip}&take={take}");

        if (groupId.HasValue)
            sb.Append($"&groupId={groupId}");

        if (lessonId.HasValue)
            sb.Append($"&lessonId={lessonId}");

        if (activeOnly.HasValue)
            sb.Append($"&activeOnly={activeOnly}");

        var uri = sb.ToString();

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<HomeworkModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<HomeworkModel>> GetHomeworkByGroupIdAsync(Guid groupId, int skip = 0, int take = 15, bool? activeOnly = null)
    {
        var sb = new StringBuilder($"/Api/V1.0/Groups/{groupId}/Homeworks");
        sb.Append($"?skip={skip}&take={take}");

        if (activeOnly.HasValue)
            sb.Append($"&activeOnly={activeOnly}");

        var uri = sb.ToString();

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<HomeworkModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<HomeworkDetailModel> GetHomeworkByIdAsync(Guid homeworkId)
    {
        var uri = $"/Api/V1.0/Homeworks/{homeworkId}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<HomeworkDetailModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<HomeworkModel>> GetTeacherHomeworksAsync(int skip = 0, int take = 15, Guid? groupId = null, bool? activeOnly = null)
    {
        var sb = new StringBuilder("/Api/V1.0/Homeworks/Teacher");
        sb.Append($"?skip={skip}&take={take}");

        if (groupId.HasValue)
            sb.Append($"&groupId={groupId}");

        if (activeOnly.HasValue)
            sb.Append($"&activeOnly={activeOnly}");

        var uri = sb.ToString();

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<HomeworkModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Guid> CreateHomeworkAsync(string title, string? comment, DateTime deadline, Guid groupId, Guid? lessonId, Stream file, string fileName)
    {
        var uri = "/Api/V1.0/Homeworks";

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(title), "Title");

        if (!string.IsNullOrEmpty(comment))
            form.Add(new StringContent(comment), "Comment");

        form.Add(new StringContent(deadline.ToString("O")), "Deadline");
        form.Add(new StringContent(groupId.ToString()), "GroupId");

        if (lessonId.HasValue)
            form.Add(new StringContent(lessonId.Value.ToString()), "LessonId");

        form.Add(new StreamContent(file), "File", fileName);

        var response = await _http.PostAsync(uri, form);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    public async Task UpdateHomeworkAsync(Guid homeworkId, string? title = null, string? comment = null, DateTime? deadline = null, Guid? lessonId = null, Stream? file = null, string? fileName = null)
    {
        var uri = $"/Api/V1.0/Homeworks/{homeworkId}";

        using var form = new MultipartFormDataContent();

        if (!string.IsNullOrEmpty(title))
            form.Add(new StringContent(title), "Title");

        if (comment is not null)
            form.Add(new StringContent(comment), "Comment");

        if (deadline.HasValue)
            form.Add(new StringContent(deadline.Value.ToString("O")), "Deadline");

        if (lessonId.HasValue)
            form.Add(new StringContent(lessonId.Value.ToString()), "LessonId");

        if (file is not null && !string.IsNullOrEmpty(fileName))
            form.Add(new StreamContent(file), "File", fileName);

        var response = await _http.PutAsync(uri, form);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteHomeworkAsync(Guid homeworkId)
    {
        var uri = $"/Api/V1.0/Homeworks/{homeworkId}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<(Stream Stream, string FileName, string ContentType)> DownloadHomeworkFileAsync(Guid homeworkId)
    {
        var uri = $"/Api/V1.0/Homeworks/{homeworkId}:Download";

        var response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        var fileName = response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? $"homework_{homeworkId}";

        var contentType = response.Content.Headers.ContentType?.MediaType
            ?? "application/octet-stream";

        var stream = await response.Content.ReadAsStreamAsync();

        return (stream, fileName, contentType);
    }

    public async Task<(Stream Stream, string FileName, string ContentType)> DownloadSubmissionFileAsync(Guid submissionId)
    {
        var uri = $"/Api/V1.0/Homeworks/Submissions/{submissionId}:Download";

        var response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        var fileName = response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? $"submission_{submissionId}";

        var contentType = response.Content.Headers.ContentType?.MediaType
            ?? "application/octet-stream";

        var stream = await response.Content.ReadAsStreamAsync();

        return (stream, fileName, contentType);
    }

    public async Task<(Stream Stream, string FileName, string ContentType)> DownloadMySubmissionFileAsync(Guid homeworkId)
    {
        var uri = $"/Api/V1.0/Homeworks/{homeworkId}/MySubmission:Download";

        var response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        var fileName = response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? $"my_submission_{homeworkId}";

        var contentType = response.Content.Headers.ContentType?.MediaType
            ?? "application/octet-stream";

        var stream = await response.Content.ReadAsStreamAsync();

        return (stream, fileName, contentType);
    }

    public async Task<Page<HomeworkSubmissionModel>> GetSubmissionsAsync(Guid homeworkId, int skip = 0, int take = 15, SubmissionStatus? status = null)
    {
        var sb = new StringBuilder($"/Api/V1.0/Homeworks/{homeworkId}/Submissions");
        sb.Append($"?skip={skip}&take={take}");

        if (status.HasValue)
            sb.Append($"&status={(int)status.Value}");

        var uri = sb.ToString();

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<HomeworkSubmissionModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task GradeSubmissionAsync(Guid submissionId, int point, string? note = null)
    {
        var uri = $"/Api/V1.0/Homeworks/Submissions/{submissionId}:Grade";

        var request = new GradeSubmissionRequest { Point = point, Note = note };

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task RejectSubmissionAsync(Guid submissionId, string? reason = null)
    {
        var uri = $"/Api/V1.0/Homeworks/Submissions/{submissionId}:Reject";

        var request = new RejectSubmissionRequest { Reason = reason };

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteSubmissionAsync(Guid submissionId)
    {
        var uri = $"/Api/V1.0/Homeworks/Submissions/{submissionId}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<Page<HomeworkModel>> GetMyHomeworksAsync(int skip = 0, int take = 15, bool? pendingOnly = null)
    {
        var sb = new StringBuilder("/Api/V1.0/Homeworks/My");
        sb.Append($"?skip={skip}&take={take}");

        if (pendingOnly.HasValue)
            sb.Append($"&pendingOnly={pendingOnly}");

        var uri = sb.ToString();

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<HomeworkModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<HomeworkSubmissionModel?> GetMySubmissionAsync(Guid homeworkId)
    {
        var uri = $"/Api/V1.0/Homeworks/{homeworkId}/MySubmission";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
            return null;

        return await response.Content.ReadFromJsonAsync<HomeworkSubmissionModel>(_serializerOptions);
    }

    public async Task<Guid> SubmitHomeworkAsync(Guid homeworkId, Stream file, string fileName, string? note = null)
    {
        var uri = $"/Api/V1.0/Homeworks/{homeworkId}:Submit";

        using var form = new MultipartFormDataContent();
        form.Add(new StreamContent(file), "File", fileName);

        if (!string.IsNullOrEmpty(note))
            form.Add(new StringContent(note), "Note");

        var response = await _http.PostAsync(uri, form);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Guid>();
    }

}