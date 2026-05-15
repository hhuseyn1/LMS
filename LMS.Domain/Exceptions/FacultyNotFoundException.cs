namespace LMS.Domain.Exceptions;

public class FacultyNotFoundException : NotFoundException
{
    public FacultyNotFoundException()
        : base("Faculty not found.")
    { }

    public FacultyNotFoundException(Guid facultyId)
        : base($"Faculty '{facultyId}' not found.")
    { }
}
