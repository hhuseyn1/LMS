using LMS.API.Services;

namespace LMS.Tests;

public class AttemptTrackerTests
{
    [Fact]
    public async Task ConcurrentIncrements_AreNotLost()
    {
        var tracker = new InMemoryAttemptTracker();

        await Task.WhenAll(Enumerable.Range(0, 200).Select(_ => tracker.AddAsync("key", 1, TimeSpan.FromMinutes(1))));

        Assert.Equal(201, await tracker.AddAsync("key", 1, TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public async Task Reset_ClearsTheCounter()
    {
        var tracker = new InMemoryAttemptTracker();
        await tracker.AddAsync("key", 5, TimeSpan.FromMinutes(1));

        await tracker.ResetAsync("key");

        Assert.Equal(1, await tracker.AddAsync("key", 1, TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public async Task ExpiredWindows_StartOver()
    {
        var tracker = new InMemoryAttemptTracker();
        await tracker.AddAsync("key", 3, TimeSpan.FromMilliseconds(1));
        await Task.Delay(20);

        Assert.Equal(1, await tracker.AddAsync("key", 1, TimeSpan.FromMinutes(1)));
    }
}
