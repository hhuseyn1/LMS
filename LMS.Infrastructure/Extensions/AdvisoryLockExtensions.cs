using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace LMS.Infrastructure.Extensions;

public static class AdvisoryLockExtensions
{
    // Separate lock "namespaces" so a teacher id, room id, and group id can never collide with
    // each other's hashed key, even though they're hashed into the same 32-bit int space.
    private const int TeacherLockClass = 1;
    private const int RoomLockClass = 2;
    private const int GroupLockClass = 3;

    // Acquires transaction-scoped Postgres advisory locks (pg_advisory_xact_lock, NOT the
    // session-scoped pg_advisory_lock) for every schedule resource a conflict-check-then-write
    // operation is about to touch. A second concurrent call for an overlapping resource blocks
    // here until the first transaction commits or rolls back, closing the check-then-act race
    // instead of racing past it. Locks auto-release at the end of the ambient transaction — never
    // leak across pooled connections, even on an unhandled exception.
    //
    // Always acquired in the same fixed order — teachers, then room, then group — regardless of
    // which axes a given call needs, so two operations that both lock overlapping resources can
    // never deadlock by acquiring them in different orders. Must be called after an explicit
    // transaction (Database.BeginTransactionAsync) is already open; without one, each lock call
    // would run in its own implicit auto-committed transaction and release immediately.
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
}
