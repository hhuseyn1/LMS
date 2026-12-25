using LMS.Application.Constants;
using LMS.Application.Interfaces;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace LMS.Infrastructure.Services;

public class SessionValidator(ApplicationDbContext context, IDistributedCache cache) : ISessionValidator
{
    private readonly ApplicationDbContext _context = context;
    private readonly IDistributedCache _cache = cache;

    public async Task<bool> IsActiveAsync(Guid sessionId)
    {
        var cacheKey = AppConstants.SessionCacheKey(sessionId);

        var cached = await _cache.GetStringAsync(cacheKey);
        if (cached is not null)
            return cached == "1";

        var exists = await ExistsAsync(sessionId);
        await _cache.SetStringAsync(cacheKey, exists ? "1" : "0",
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = AppConstants.SessionCacheTtl });

        // The session may have been revoked between the read and the cache write. Revoking deletes the row before
        // the cache entry, so a second read catches it.
        if (exists && !await ExistsAsync(sessionId))
        {
            await _cache.RemoveAsync(cacheKey);
            return false;
        }

        return exists;
    }

    private Task<bool> ExistsAsync(Guid sessionId) =>
        _context.Sessions.AsNoTracking().AnyAsync(session => session.Id == sessionId);
}
