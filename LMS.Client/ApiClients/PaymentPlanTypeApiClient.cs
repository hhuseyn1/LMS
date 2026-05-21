using System.Net.Http.Json;
using System.Text.Json;
using LMS.Client.Services;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Client.ApiClients;

public class PaymentPlanTypeApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public PaymentPlanTypeApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
        _serializerOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<PaymentPlanTypeModel[]> GetAllAsync()
    {
        var response = await _http.GetAsync("/Api/V1.0/PaymentPlanTypes");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<PaymentPlanTypeModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<PaymentPlanTypeModel> CreateAsync(CreatePaymentPlanTypeRequest request)
    {
        var response = await _http.PostAsJsonAsync("/Api/V1.0/PaymentPlanTypes", request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<PaymentPlanTypeModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<PaymentPlanTypeModel> UpdateAsync(Guid id, UpdatePaymentPlanTypeRequest request)
    {
        var response = await _http.PutAsJsonAsync($"/Api/V1.0/PaymentPlanTypes/{id}", request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<PaymentPlanTypeModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task DeleteAsync(Guid id)
    {
        var response = await _http.DeleteAsync($"/Api/V1.0/PaymentPlanTypes/{id}");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}
