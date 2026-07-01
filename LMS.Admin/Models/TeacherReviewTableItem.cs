using LMS.Domain.Models;

namespace LMS.Admin.Models;

public class TeacherReviewTableItem(TeacherReviewModel review)
{
    public Guid Id { get; set; } = review.Id;
    public string? TeacherName { get; set; } = review.TeacherName;
    public int Stars { get; set; } = review.Stars;
    public DateTime CreatedAt { get; set; } = review.CreatedAt;
    public string? Comment { get; set; } = review.Comment;
}
