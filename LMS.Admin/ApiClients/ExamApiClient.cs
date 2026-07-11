using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LMS.Admin.Services;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Admin.ApiClients;

public class ExamApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public ExamApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
    }

    public async Task<Guid> CreateExamAsync(CreateExamRequest request)
    {
        const string uri = "/Api/V1.0/Exams";

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Guid>(_serializerOptions);
    }

    public async Task<Page<ExamModel>> GetExamsByGroupIdAsync(Guid groupId, int skip = 0, int take = 15)
    {
        var sb = new StringBuilder($"/Api/V1.0/Exams/Group/{groupId}");
        sb.Append($"?skip={skip}&take={take}");

        var response = await _http.GetAsync(sb.ToString());

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<ExamModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<ExamModel>> GetExamsForStudentAsync(int skip = 0, int take = 15)
    {
        var uri = $"/Api/V1.0/Exams/Student?skip={skip}&take={take}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<ExamModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<byte[]> DownloadExamGuideAsync(Guid examId)
    {
        var uri = $"/Api/V1.0/Exams/{examId}/ProjectGuide";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadAsByteArrayAsync();
    }

    public async Task UploadExamGuideAsync(Guid examId, Stream fileStream, string fileName, string? contentType = null)
    {
        var uri = $"/Api/V1.0/Exams/{examId}/ProjectGuide";

        using var form = new MultipartFormDataContent();
        var fileContent = new StreamContent(fileStream);
        if (!string.IsNullOrWhiteSpace(contentType))
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        form.Add(fileContent, "file", fileName);

        var response = await _http.PostAsync(uri, form);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<Page<ExamSubmissionModel>> GetSubmissionsAsync(Guid examId, int skip = 0, int take = 15)
    {
        var sb = new StringBuilder($"/Api/V1.0/Exams/{examId}/Submissions");
        sb.Append($"?skip={skip}&take={take}");

        var response = await _http.GetAsync(sb.ToString());

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<ExamSubmissionModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<ExamSubmissionModel>> GetMyExamSubmissionsAsync(int skip = 0, int take = 15)
    {
        var uri = $"/Api/V1.0/Exams/MySubmissions?skip={skip}&take={take}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<ExamSubmissionModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<ExamSubmissionModel>> GetExamSubmissionsForStudentAsync(Guid studentId, int skip = 0, int take = 15)
    {
        var uri = $"/Api/V1.0/Exams/Submissions/Student/{studentId}?skip={skip}&take={take}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<ExamSubmissionModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<ExamSubmissionModel[]> GetExamAttemptsAsync(Guid examId, Guid studentId)
    {
        var uri = $"/Api/V1.0/Exams/{examId}/Submissions/{studentId}/Attempts";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<ExamSubmissionModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<ExamSubmissionModel[]> GetMyExamAttemptsAsync(Guid examId)
    {
        var uri = $"/Api/V1.0/Exams/{examId}/MyAttempts";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<ExamSubmissionModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Guid> SubmitExamAsync(Guid examId, Stream fileStream, string fileName, string? note = null)
    {
        var uri = $"/Api/V1.0/Exams/{examId}/Submissions";

        using var form = new MultipartFormDataContent();
        form.Add(new StreamContent(fileStream), "file", fileName);

        if (note is not null)
            form.Add(new StringContent(note), "note");

        var response = await _http.PostAsync(uri, form);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Guid>(_serializerOptions);
    }

    public async Task GradeSubmissionAsync(Guid submissionId, GradeExamSubmissionRequest request)
    {
        var uri = $"/Api/V1.0/Exams/Submissions/{submissionId}/Grade";

        var response = await _http.PutAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task ResetSubmissionAsync(Guid submissionId, bool confirm = false)
    {
        var uri = $"/Api/V1.0/Exams/Submissions/{submissionId}?confirm={confirm.ToString().ToLowerInvariant()}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<byte[]> DownloadSubmissionFileAsync(Guid submissionId)
    {
        var uri = $"/Api/V1.0/Exams/Submissions/{submissionId}/File";
        var response = await _http.GetAsync(uri);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
        return await response.Content.ReadAsByteArrayAsync();
    }

    public async Task DeleteMySubmissionAsync(Guid submissionId)
    {
        var uri = $"/Api/V1.0/Exams/MySubmissions/{submissionId}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}
