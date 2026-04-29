using LMS.Domain.Models.Requests;
using LMS.Infrastructure.ApiClients;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace LMS.Admin.Services;

public class CustomAuthenticationStateProvider(
    TokenProvider tokenProvider,
    AuthenticationApiClient authenticationApiClient,
    UserApiClient userApiClient,
    ILogger<CustomAuthenticationStateProvider> logger) : AuthenticationStateProvider
{
    private readonly TokenProvider _tokenProvider = tokenProvider;
    private readonly AuthenticationApiClient _authenticationApiClient = authenticationApiClient;
    private readonly UserApiClient _userApiClient = userApiClient;
    private readonly ILogger<CustomAuthenticationStateProvider> _logger = logger;

    private ClaimsPrincipal? _userIdentity;

    public Guid? UserId { get; private set; }

    public async Task<bool> LoginAsync(LoginRequest loginRequest)
    {
        var tokens = await _authenticationApiClient.LoginAsync(loginRequest);

        if (tokens is null || string.IsNullOrEmpty(tokens.AccessToken))
            return false;

        await _tokenProvider.SetTokensAsync(tokens);

        _userIdentity = await GetUserIdentityAsync() ?? new ClaimsPrincipal();

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

        return true;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (_userIdentity is not null)
            return new AuthenticationState(_userIdentity);

        await _tokenProvider.SyncTokensWithStorageAsync();

        if (!_tokenProvider.IsAuthenticated)
        {
            _userIdentity = new ClaimsPrincipal();
            return new AuthenticationState(_userIdentity);
        }

        _userIdentity = await GetUserIdentityAsync() ?? new ClaimsPrincipal();

        return new AuthenticationState(_userIdentity);
    }

    public async Task LogoutAsync()
    {
        try
        {
            await _userApiClient.LogoutAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Logout API call failed");
        }

        await _tokenProvider.ClearAsync();

        _userIdentity = new ClaimsPrincipal();
        UserId = null;

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private async Task<ClaimsPrincipal?> GetUserIdentityAsync()
    {
        try
        {
            var user = await _userApiClient.GetSelfAsync();

            UserId = user.Id;

            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Name ?? "unknown"),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            ], "Custom Authentication");

            return new ClaimsPrincipal(identity);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch user identity");

            if (!_tokenProvider.IsAuthenticated)
            {
                _userIdentity = new ClaimsPrincipal();
                UserId = null;
            }
            return null;
        }
    }
}