using System.Net.Http.Json;
using System.Text.Json;
using LMS.Client.Services;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Client.ApiClients;

public class AcademicLeaveApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public AcademicLeaveApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
        _serializerOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<AcademicLeaveModel[]> GetLeavesAsync(Guid studentId)
    {
        var response = await _http.GetAsync($"/Api/V1.0/Students/{studentId}/AcademicLeave");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<AcademicLeaveModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<AcademicLeaveModel> GrantLeaveAsync(Guid studentId, GrantAcademicLeaveRequest request)
    {
        var response = await _http.PostAsJsonAsync($"/Api/V1.0/Students/{studentId}/AcademicLeave", request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<AcademicLeaveModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task EndLeaveAsync(Guid studentId, Guid leaveId)
    {
        var response = await _http.PostAsync(
            $"/Api/V1.0/Students/{studentId}/AcademicLeave/{leaveId}/End", null);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}
