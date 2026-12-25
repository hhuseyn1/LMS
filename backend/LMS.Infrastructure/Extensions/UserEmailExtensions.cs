using LMS.Domain.Entities;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Extensions;

public static class UserEmailExtensions
{
    /// <summary>Case-insensitive, and includes soft-deleted users so their address cannot be reused.</summary>
    /// <summary>Addresses are stored and compared trimmed and in lower case.</summary>
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static IQueryable<User> WithEmail(this ApplicationDbContext context, string email)
    {
        var lowered = NormalizeEmail(email);

        return context.Users.IgnoreQueryFilters().Where(user => user.Email.ToLower() == lowered);
    }
}
