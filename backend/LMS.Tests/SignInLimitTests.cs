using LMS.API.Configs;
using LMS.API.Services;
using LMS.Domain.Exceptions;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Services;
using LMS.Infrastructure.Settings;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace LMS.Tests;

public class SignInLimitTests
{
    [Fact]
    public async Task RetriesOnOneLockedAccount_DoNotLockOthersBehindTheSameAddress()
    {
        await using ApplicationDbContext context = TestDatabase.Create();
        var service = new AuthenticationService(context, Options.Create(new AuthenticationSettings()), new PasswordHasher(),
            new InMemoryAttemptTracker(), new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())));

        Task SignIn(string email) => service.LoginAsync(new LoginRequest { Email = email, Password = "wrong" }, "203.0.113.5");

        for (var attempt = 0; attempt < 5; attempt++)
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => SignIn("locked@example.com"));
        for (var attempt = 0; attempt < 50; attempt++)
            await Assert.ThrowsAsync<TooManyRequestsException>(() => SignIn("locked@example.com"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => SignIn("other@example.com"));
    }

    [Theory]
    [InlineData("ApiSettings:KnownProxies:0", "", false)]
    [InlineData("ApiSettings:KnownProxies:0", "172.20.0.1", true)]
    [InlineData("ApiSettings:KnownNetworks:0", "172.20.0.0/16", true)]
    public void EmptyProxyEntries_CountAsNotConfigured(string key, string value, bool expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })
            .Build();

        Assert.Equal(expected, InfrastructureConfig.HasKnownProxies(configuration));
    }
}
