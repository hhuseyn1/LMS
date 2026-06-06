using LMS.Domain.Models;

namespace LMS.Admin.Models;

public sealed class AdminExamRowModel
{
    public required ExamModel Exam { get; init; }
    public ExamSubmissionModel? Submission { get; init; }
}

public sealed class PreviewInstallment
{
    public DateOnly Date { get; init; }
    public decimal Amount { get; init; }
    public string? Label { get; init; }
}

public sealed class NewInstallmentRow
{
    public DateTime DueDate { get; set; } = DateTime.Today.AddMonths(1);
    public decimal Amount { get; set; }
    public string? Label { get; set; }
}
