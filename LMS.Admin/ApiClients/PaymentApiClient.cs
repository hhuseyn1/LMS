using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LMS.Admin.Services;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Admin.ApiClients;

public class PaymentApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public PaymentApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task<PaymentScheduleModel[]> GetSchedulesAsync(Guid studentId)
    {
        var response = await _http.GetAsync($"/Api/V1.0/Payments/Students/{studentId}/Schedules");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<PaymentScheduleModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<PaymentScheduleModel> CreateScheduleAsync(Guid studentId, CreatePaymentScheduleRequest request)
    {
        var response = await _http.PostAsJsonAsync($"/Api/V1.0/Payments/Students/{studentId}/Schedules", request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<PaymentScheduleModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<PaymentScheduleModel> CreateScheduleFromPlanAsync(Guid studentId, CreateScheduleFromPlanRequest request)
    {
        var response = await _http.PostAsJsonAsync($"/Api/V1.0/Payments/Students/{studentId}/Schedules/FromPlan", request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<PaymentScheduleModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<PaymentScheduleModel> SwitchPaymentPlanAsync(Guid studentId, Guid scheduleId, SwitchPaymentPlanRequest request)
    {
        var response = await _http.PostAsJsonAsync(
            $"/Api/V1.0/Payments/Students/{studentId}/Schedules/{scheduleId}:SwitchPlan", request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<PaymentScheduleModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task DeleteScheduleAsync(Guid scheduleId)
    {
        var response = await _http.DeleteAsync($"/Api/V1.0/Payments/Schedules/{scheduleId}");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<string> CreateCheckoutSessionAsync(Guid installmentId)
    {
        var response = await _http.PostAsync($"/Api/V1.0/Payments/Installments/{installmentId}/Checkout", null);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        var result = await response.Content.ReadFromJsonAsync<CheckoutUrlResponse>(_serializerOptions);
        return result?.Url ?? throw new ApiRequestException("Checkout URL was not received.");
    }

    public async Task<string> CreateCheckoutSessionAsync(IEnumerable<Guid> installmentIds)
    {
        var request = new CheckoutInstallmentsRequest { InstallmentIds = installmentIds.ToList() };
        var response = await _http.PostAsJsonAsync("/Api/V1.0/Payments/Checkout", request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        var result = await response.Content.ReadFromJsonAsync<CheckoutUrlResponse>(_serializerOptions);
        return result?.Url ?? throw new ApiRequestException("Checkout URL was not received.");
    }

    public async Task FreezeStudentAsync(Guid studentId)
    {
        var response = await _http.PostAsync($"/Api/V1.0/Payments/Students/{studentId}/Freeze", null);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UnfreezeStudentAsync(Guid studentId)
    {
        var response = await _http.PostAsync($"/Api/V1.0/Payments/Students/{studentId}/Unfreeze", null);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<Page<OverdueStudentModel>> GetOverdueStudentsAsync(int skip = 0, int take = 15, string? orderBy = null, bool? isDescending = null, string? filterBy = null, string? filterValue = null)
    {
        var sb = new StringBuilder("/Api/V1.0/Payments/Overdue");
        sb.Append($"?skip={skip}&take={take}");

        if (!string.IsNullOrWhiteSpace(orderBy))
            sb.Append($"&orderBy={Uri.EscapeDataString(orderBy)}");

        if (isDescending.HasValue)
            sb.Append($"&isDescending={isDescending.Value}");

        if (!string.IsNullOrWhiteSpace(filterBy))
            sb.Append($"&filterBy={Uri.EscapeDataString(filterBy)}");

        if (!string.IsNullOrWhiteSpace(filterValue))
            sb.Append($"&filterValue={Uri.EscapeDataString(filterValue)}");

        var response = await _http.GetAsync(sb.ToString());

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<OverdueStudentModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    private sealed record CheckoutUrlResponse(string Url);
}
