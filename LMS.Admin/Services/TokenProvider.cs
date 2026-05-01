using LMS.Application.Settings;
using LMS.Domain.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;

namespace LMS.Admin.Services;

public class TokenProvider : ITokenProvider
{
    private readonly LocalStorage _localStorage;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AuthSettings _authSettings;
    private TokenResponse? _tokens;

    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public TokenProvider(LocalStorage localStorage, IHttpClientFactory httpClientFactory, IOptions<AuthSettings> authOptions)
    {
        _localStorage = localStorage;
        _httpClientFactory = httpClientFactory;
        _authSettings = authOptions.Value;
    }

    public bool IsAuthenticated => _tokens is not null && !string.IsNullOrEmpty(_tokens.AccessToken);

    public async Task<string?> GetAccessTokenAsync()
    {
        _tokens ??= await GetTokensFromStorageAsync();

        if (_tokens is null)
        {
            return null;
        }

        if (_tokens.AccessTokenExpires <= DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours).AddMinutes(_authSettings.RefreshWindowMinutes))
        {
            var refreshed = await RefreshTokensAsync();
            if (!refreshed)
                return null;
        }

        return _tokens?.AccessToken;
    }

    public async Task<bool> RefreshTokensAsync()
    {
        await _refreshLock.WaitAsync();
        try
        {
            _tokens ??= await GetTokensFromStorageAsync();

            if (_tokens?.AccessTokenExpires > DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours).AddMinutes(_authSettings.RefreshWindowMinutes / 2))
            {
                return true;
            }

            if (_tokens is null)
                return false;

            if (string.IsNullOrEmpty(_tokens.RefreshToken))
            {
                await ClearAsync();
                return false;
            }

            if (_tokens.RefreshTokenExpires <= DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours))
            {
                await ClearAsync();
                return false;
            }

            try
            {
                var httpClient = _httpClientFactory.CreateClient("AuthRefresh");

                var request = new RefreshRequest
                {
                    AccessToken = _tokens.AccessToken!,
                    RefreshToken = _tokens.RefreshToken!
                };

                var response = await httpClient.PostAsJsonAsync("Api/V1.0/Refresh", request);

                if (!response.IsSuccessStatusCode)
                {
                    await ClearAsync();
                    return false;
                }

                var tokens = await response.Content.ReadFromJsonAsync<TokenResponse>();

                if (tokens is null)
                {
                    await ClearAsync();
                    return false;
                }

                await SetTokensAsync(tokens);
                return true;
            }
            catch
            {
                await ClearAsync();
                return false;
            }
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private async Task<TokenResponse?> GetTokensFromStorageAsync()
    {
        try
        {
            var json = await _localStorage.GetValueAsync<string>("tokens");

            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            var tokens = JsonSerializer.Deserialize<TokenResponse>(json);
            return tokens;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task SetTokensAsync(TokenResponse tokens)
    {
        _tokens = tokens;
        var json = JsonSerializer.Serialize(tokens);
        await _localStorage.SetValueAsync("tokens", json);
    }

    public async Task<bool> SyncTokensWithStorageAsync()
    {
        var tokens = await GetTokensFromStorageAsync();

        if (tokens?.AccessToken == _tokens?.AccessToken)
            return false;

        _tokens = tokens;
        return true;
    }

    public async Task ClearAsync()
    {
        _tokens = null;
        await _localStorage.ClearAsync();
    }
}