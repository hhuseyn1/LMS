using LMS.Domain.Entities;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Extensions;

public static class UserEmailExtensions
{
    /// <summary>Case-insensitive, and includes soft-deleted users so their address cannot be reused.</summary>
    public static IQueryable<User> WithEmail(this ApplicationDbContext context, string email)
    {
        var lowered = email.Trim().ToLowerInvariant();

        return context.Users.IgnoreQueryFilters().Where(user => user.Email.ToLower() == lowered);
    }
}
