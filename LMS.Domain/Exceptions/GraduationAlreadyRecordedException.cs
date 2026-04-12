namespace LMS.Domain.Exceptions;

public class GraduationAlreadyRecordedException : Exception
{
    public GraduationAlreadyRecordedException() : base("Graduation has already been recorded for this student.") { }
}
