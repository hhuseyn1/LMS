using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace LMS.Infrastructure.Extensions;

public static class AdvisoryLockExtensions
{

    private const int TeacherLockClass = 1;
    private const int RoomLockClass = 2;
    private const int GroupLockClass = 3;
    private const int StudentWalletLockClass = 4;
    private const int StudentScheduleLockClass = 5;
    private const int EmailLockClass = 6;

    public static async Task AcquireScheduleLocksAsync(
        this DatabaseFacade database,
        IEnumerable<Guid>? teacherIds = null,
        int? roomId = null,
        Guid? groupId = null)
    {
        foreach (var teacherId in (teacherIds ?? []).Distinct().OrderBy(id => id))
        {
            var key = teacherId.ToString();
            await database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock({TeacherLockClass}, hashtext({key}))");
        }

        if (roomId.HasValue)
        {
            await database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock({RoomLockClass}, {roomId.Value})");
        }

        if (groupId.HasValue)
        {
            var key = groupId.Value.ToString();
            await database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock({GroupLockClass}, hashtext({key}))");
        }
    }

    public static async Task AcquireStudentWalletLockAsync(this DatabaseFacade database, Guid studentId)
    {
        var key = studentId.ToString();
        await database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({StudentWalletLockClass}, hashtext({key}))");
    }

    public static async Task AcquireStudentScheduleLockAsync(this DatabaseFacade database, Guid studentId)
    {
        var key = studentId.ToString();
        await database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({StudentScheduleLockClass}, hashtext({key}))");
    }

    /// <summary>
    /// Emails are unique across students, teachers, managers and admins, but each role has its own table,
    /// so the check-then-insert is serialised per address.
    /// </summary>
    public static async Task AcquireEmailLockAsync(this DatabaseFacade database, string email)
    {
        var key = email.Trim().ToLowerInvariant();
        await database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({EmailLockClass}, hashtext({key}))");
    }
}
