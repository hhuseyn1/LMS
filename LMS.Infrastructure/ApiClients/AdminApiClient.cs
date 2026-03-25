using System.Net.Http.Json;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Responses;

namespace LMS.Infrastructure.ApiClients;

public class AdminApiClient(HttpClient http)
{
    private readonly HttpClient _http = http;

    public async Task<AdminDashboardStatsModel> GetDashboardStatsAsync(int months = 6)
    {
        var uri = $"/Api/V1.0/Admin/Dashboard?months={months}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<AdminDashboardStatsModel>()
            ?? throw new ApiRequestException("Dashboard data could not be loaded.");
    }
}