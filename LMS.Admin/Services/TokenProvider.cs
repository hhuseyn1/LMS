using LMS.Domain.Interfaces;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using System.Net.Http.Json;
using System.Text.Json;

namespace LMS.Admin.Services;

public class TokenProvider : ITokenProvider
{
    private readonly LocalStorage _localStorage;
    private readonly IHttpClientFactory _httpClientFactory;
    private TokenResponse? _tokens;

    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private bool _isRefreshing = false;

    public TokenProvider(LocalStorage localStorage, IHttpClientFactory httpClientFactory)
    {
        _localStorage = localStorage;
        _httpClientFactory = httpClientFactory;
    }

    public bool IsAuthenticated => _tokens is not null && !string.IsNullOrEmpty(_tokens.AccessToken);

    public async Task<string?> GetAccessTokenAsync()
    {
        _tokens ??= await GetTokensFromStorageAsync();

        if (_tokens is null)
        {
            return null;
        }

        var timeLeft = _tokens.AccessTokenExpires - DateTime.UtcNow;

        if (_tokens.AccessTokenExpires <= DateTime.UtcNow.AddMinutes(2))
        {
            var refreshed = await RefreshTokensAsync();
            if (!refreshed)
                return null;
        }

        return _tokens?.AccessToken;
    }

    public async Task<string?> GetRefreshTokenAsync()
    {
        _tokens ??= await GetTokensFromStorageAsync();
        return _tokens?.RefreshToken;
    }

    public async Task<DateTime?> GetAccessTokenExpiresAsync()
    {
        _tokens ??= await GetTokensFromStorageAsync();
        return _tokens?.AccessTokenExpires;
    }

    public async Task<DateTime?> GetRefreshTokenExpiresAsync()
    {
        _tokens ??= await GetTokensFromStorageAsync();
        return _tokens?.RefreshTokenExpires;
    }

    public async Task<bool> RefreshTokensAsync()
    {

        if (_isRefreshing)
        {
            await _refreshLock.WaitAsync();
            _refreshLock.Release();
            return _tokens is not null;
        }

        await _refreshLock.WaitAsync();
        _isRefreshing = true;

        try
        {
            _tokens ??= await GetTokensFromStorageAsync();

            if (_tokens is not null && _tokens.AccessTokenExpires > DateTime.UtcNow.AddMinutes(2))
            {
                return true;
            }

            if (_tokens is null)
            {
                return false;
            }

            if (string.IsNullOrEmpty(_tokens.RefreshToken))
            {
                await ClearAsync();
                return false;
            }

            if (_tokens.RefreshTokenExpires <= DateTime.UtcNow)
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
                    var errorContent = await response.Content.ReadAsStringAsync();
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
            catch (Exception)
            {
                await ClearAsync();
                return false;
            }
        }
        finally
        {
            _isRefreshing = false;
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