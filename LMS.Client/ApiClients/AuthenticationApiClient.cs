using LMS.Domain.Exceptions;
using LMS.Domain.Interfaces;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace LMS.Client.ApiClients;

public class AuthenticationApiClient(HttpClient http, ITokenProvider tokenProvider)
{
    private readonly HttpClient _http = http;
    private readonly ITokenProvider _tokenProvider = tokenProvider;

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
        var token = await _tokenProvider.GetAccessTokenAsync();
        var uri = $"/Api/V1.0/{userId}:Reset-password";

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrEmpty(token))
        {
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await _http.SendAsync(httpRequest);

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
