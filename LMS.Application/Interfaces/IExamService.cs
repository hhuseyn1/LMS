using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IExamService
{
    Task<Guid> CreateExamAsync(CreateExamRequest request, Guid createdByUserId);

    Task UploadExamProjectGuideAsync(Guid examId, Stream fileStream, string fileName, string? contentType, Guid teacherId);

    Task<Guid> SubmitExamAsync(Guid studentId, Guid examId, Stream fileStream, string fileName, string? note);

    Task GradeExamSubmissionAsync(Guid submissionId, GradeExamSubmissionRequest request, Guid teacherId);

    Task<ExamModel> GetExamByIdAsync(Guid examId, Guid userId);

    Task<Page<ExamModel>> GetExamsForGroupAsync(Guid groupId, Guid callerId, Roles callerRole, int skip = 0, int take = 15);

    Task<Page<ExamModel>> GetExamsForTeacherAsync(Guid teacherId, int skip = 0, int take = 15, Guid? groupId = null);

    Task<Page<ExamModel>> GetExamsForStudentAsync(Guid studentId, int skip = 0, int take = 15);

    Task<Page<ExamSubmissionModel>> GetExamSubmissionsAsync(Guid examId, Guid callerId, int skip = 0, int take = 15);

    Task<Page<ExamSubmissionModel>> GetExamSubmissionsForStudentAsync(Guid studentId, int skip = 0, int take = 15);

    Task<ExamSubmissionModel[]> GetExamAttemptsAsync(Guid examId, Guid studentId, Guid userId);

    Task<(Stream FileStream, string FileName, string ContentType)> DownloadExamGuideAsync(Guid examId, Guid userId);

    Task<(Stream FileStream, string FileName)> DownloadExamSubmissionAsync(Guid submissionId, Guid userId);

    Task ResetExamSubmissionAsync(Guid submissionId, bool confirmDeleteAllAttempts, Guid callerId);

    Task DeleteMySubmissionAsync(Guid studentId, Guid submissionId);
}
