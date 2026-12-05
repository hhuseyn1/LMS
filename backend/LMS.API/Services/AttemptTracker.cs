using LMS.Application.Interfaces;
using StackExchange.Redis;
using System.Collections.Concurrent;

namespace LMS.API.Services;

public class RedisAttemptTracker(IConnectionMultiplexer redis) : IAttemptTracker
{
    private const string Prefix = "LMS:attempts:";

    private readonly IDatabase _database = redis.GetDatabase();

    public async Task<long> AddAsync(string key, long delta, TimeSpan window)
    {
        var redisKey = Prefix + key;
        var value = await _database.StringIncrementAsync(redisKey, delta);

        if (await _database.KeyTimeToLiveAsync(redisKey) is null)
            await _database.KeyExpireAsync(redisKey, window);

        return value;
    }

    public async Task ResetAsync(string key) => await _database.KeyDeleteAsync(Prefix + key);
}

public class InMemoryAttemptTracker : IAttemptTracker
{
    private readonly ConcurrentDictionary<string, (long Value, DateTime Expires)> _entries = new();

    public Task<long> AddAsync(string key, long delta, TimeSpan window)
    {
        var now = DateTime.UtcNow;

        var entry = _entries.AddOrUpdate(
            key,
            _ => (delta, now + window),
            (_, current) => current.Expires <= now ? (delta, now + window) : (current.Value + delta, current.Expires));

        if (_entries.Count > 10_000)
        {
            foreach (var stale in _entries.Where(pair => pair.Value.Expires <= now).Select(pair => pair.Key).ToList())
                _entries.TryRemove(stale, out _);
        }

        return Task.FromResult(entry.Value);
    }

    public Task ResetAsync(string key)
    {
        _entries.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}
