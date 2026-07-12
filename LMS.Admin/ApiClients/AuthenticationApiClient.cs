using LMS.Domain.Exceptions;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using System.Net.Http.Json;

namespace LMS.Admin.ApiClients;

public class AuthenticationApiClient(HttpClient http)
{
    private readonly HttpClient _http = http;

    public async Task<TokenResponse> LoginAsync(LoginRequest request)
    {
        var uri = "/Api/V1.0/Login";

        var response = await _http.PostAsJsonAsync(uri, request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();

            // 403 on login means the (valid-credentials) student is frozen — surface a typed
            // signal so the login page can show the explanatory message.
            if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                throw new AccountFrozenException();

            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<TokenResponse>()
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<TokenResponse> RegisterAdminAsync(RegisterAdminRequest request)
    {
        var uri = "/Api/V1.0/Register/Admin";

        var response = await _http.PostAsJsonAsync(uri, request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<TokenResponse>()
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task ResetPasswordAsync(Guid userId, ResetPasswordRequest request)
    {
        // Auth is attached (and refreshed/retried on 401) by CustomAuthorizationMessageHandler,
        // the same as every other authenticated client — no manual token handling here.
        var uri = $"/Api/V1.0/{userId}:Reset-password";

        var response = await _http.PostAsJsonAsync(uri, request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<TokenResponse> RefreshAsync(RefreshRequest request)
    {
        var uri = "/Api/V1.0/Refresh";

        var response = await _http.PostAsJsonAsync(uri, request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<TokenResponse>()
            ?? throw new ApiRequestException("Failed to parse response data.");
    }
}
