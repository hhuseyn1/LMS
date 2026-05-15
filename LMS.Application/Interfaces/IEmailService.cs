namespace LMS.Application.Interfaces;

public interface IEmailService
{
    Task SendExamGradeNotificationAsync(
        string toEmail,
        string studentName,
        string examTitle,
        int grade,
        string? teacherNote);
}
