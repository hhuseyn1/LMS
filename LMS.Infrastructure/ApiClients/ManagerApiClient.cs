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

public class ManagerApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public ManagerApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
        _serializerOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<Page<ManagerModel>> GetManagersAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool? isDescending = null)
    {
        var sb = new StringBuilder("/Api/V1.0/Managers");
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

        return await response.Content.ReadFromJsonAsync<Page<ManagerModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<ManagerModel> GetManagerByIdAsync(Guid managerId)
    {
        var uri = $"/Api/V1.0/Managers/{managerId}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<ManagerModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task CreateManagerAsync(CreateManagerRequest request)
    {
        var uri = "/Api/V1.0/Managers";

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateManagerAsync(Guid managerId, UpdateManagerRequest request)
    {
        var uri = $"/Api/V1.0/Managers/{managerId}";

        var response = await _http.PutAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteManagerAsync(Guid managerId)
    {
        var uri = $"/Api/V1.0/Managers/{managerId}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}