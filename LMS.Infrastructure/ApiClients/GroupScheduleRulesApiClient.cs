using System.Net.Http.Json;
using System.Text.Json;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using LMS.Infrastructure.Services;

namespace LMS.Infrastructure.ApiClients;

public class GroupScheduleRulesApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public GroupScheduleRulesApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
        _serializerOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<GroupScheduleRuleModel[]> GetRulesAsync(Guid groupId)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}/Rules";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<GroupScheduleRuleModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<GroupScheduleRuleModel> GetRuleByIdAsync(Guid groupId, Guid ruleId)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}/Rules/{ruleId}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<GroupScheduleRuleModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task CreateRuleAsync(Guid groupId, CreateGroupScheduleRuleRequest request)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}/Rules";

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateRuleAsync(Guid groupId, Guid ruleId, UpdateGroupScheduleRuleRequest request)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}/Rules/{ruleId}";

        var response = await _http.PutAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task ChangeRuleFromDateForwardAsync(Guid groupId, Guid ruleId, ChangeRuleFromDateForwardRequest request)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}/Rules/{ruleId}:Change";

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteRuleAsync(Guid groupId, Guid ruleId)
    {
        var uri = $"/Api/V1.0/Groups/{groupId}/Rules/{ruleId}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}