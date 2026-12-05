namespace LMS.Application.Interfaces;

public interface IAttemptTracker
{
    Task<long> AddAsync(string key, long delta, TimeSpan window);
    Task ResetAsync(string key);
}
