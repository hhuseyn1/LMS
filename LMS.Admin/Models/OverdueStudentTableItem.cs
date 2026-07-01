using LMS.Domain.Models;

namespace LMS.Admin.Models;

public class OverdueStudentTableItem(OverdueStudentModel student)
{
    public Guid StudentId { get; set; } = student.StudentId;
    public string? FullName { get; set; } = student.FullName;
    public string? GroupName { get; set; } = student.GroupName;
    public int DaysOverdue { get; set; } = student.DaysOverdue;
    public decimal OverdueAmount { get; set; } = student.OverdueAmount;
    public int OverdueInstallments { get; set; } = student.OverdueInstallments;
    public string Status { get; set; } = student.IsFrozen ? "Frozen" : "Active";
}
