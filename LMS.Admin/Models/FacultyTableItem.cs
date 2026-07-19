using LMS.Domain.Models;

namespace LMS.Admin.Models;

public class FacultyTableItem(FacultyModel faculty)
{
    public Guid Id { get; set; } = faculty.Id;
    public string Name { get; set; } = faculty.Name;
    public decimal? BasePrice { get; set; } = faculty.BasePrice;
    public int GroupCount { get; set; } = faculty.GroupCount;
    public DateTime Created { get; set; } = faculty.Created;
}
