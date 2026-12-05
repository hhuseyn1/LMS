namespace LMS.Domain.Exceptions;

public class GraduationSnapshotNotFoundException : NotFoundException
{
    public GraduationSnapshotNotFoundException(Guid studentId)
        : base($"No graduation snapshot found for student '{studentId}'.")
    {
    }
}
