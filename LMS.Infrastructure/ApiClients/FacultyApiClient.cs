using System.Net.Http.Json;
using System.Text.Json;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using LMS.Infrastructure.Services;

namespace LMS.Infrastructure.ApiClients;

public class FacultyApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public FacultyApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
        _serializerOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<FacultyModel[]> GetFacultiesAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/Faculties");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<FacultyModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<FacultyModel> GetFacultyByIdAsync(Guid facultyId)
    {
        var response = await _http.GetAsync($"/Api/V1.0/Faculties/{facultyId}");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<FacultyModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task CreateFacultyAsync(CreateFacultyRequest request)
    {
        var response = await _http.PostAsJsonAsync("/Api/V1.0/Faculties", request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateFacultyAsync(Guid facultyId, UpdateFacultyRequest request)
    {
        var response = await _http.PutAsJsonAsync($"/Api/V1.0/Faculties/{facultyId}", request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteFacultyAsync(Guid facultyId)
    {
        var response = await _http.DeleteAsync($"/Api/V1.0/Faculties/{facultyId}");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}
