using LMS.Application.Models.Requests;
using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IHomeworkService
{
    Task<Page<HomeworkModel>> GetHomeworksAsync(int skip = 0, int take = 15, Guid? groupId = null, Guid? lessonId = null, bool? activeOnly = null);
    Task<HomeworkDetailModel> GetHomeworkByIdAsync(Guid homeworkId, Guid userId, Roles role);
    Task<Page<HomeworkModel>> GetHomeworksByGroupAsync(Guid groupId, Guid userId, Roles role, int skip = 0, int take = 15, bool? activeOnly = null);
    Task<Page<HomeworkModel>> GetHomeworksForTeacherAsync(Guid teacherId, int skip = 0, int take = 15, Guid? groupId = null, bool? activeOnly = null);
    Task<Guid> CreateHomeworkAsync(CreateHomeworkRequest request, Guid teacherId);
    Task UpdateHomeworkAsync(Guid homeworkId, UpdateHomeworkRequest request, Guid currentUserId, Roles currentUserRole);
    Task DeleteHomeworkAsync(Guid homeworkId, Guid currentUserId, Roles currentUserRole);
    Task<Page<HomeworkSubmissionModel>> GetSubmissionsAsync(Guid homeworkId, Guid callerId, Roles callerRole, int skip = 0, int take = 15, SubmissionStatus? status = null);
    Task<Guid> SubmitHomeworkAsync(Guid studentId, Guid homeworkId, SubmitHomeworkRequest request);
    Task GradeSubmissionAsync(Guid submissionId, GradeSubmissionRequest request, Guid teacherId, Roles callerRole);
    Task RejectSubmissionAsync(Guid submissionId, RejectSubmissionRequest request, Guid teacherId, Roles callerRole);
    Task DeleteSubmissionAsync(Guid submissionId, Guid callerId);
    Task<(Stream FileStream, string FileName)> DownloadHomeworkFileAsync(Guid homeworkId, Guid userId, Roles role);
    Task<(Stream FileStream, string FileName)> DownloadSubmissionFileAsync(Guid submissionId, Guid userId, Roles role);
    Task<(Stream FileStream, string FileName)> DownloadMySubmissionFileAsync(Guid studentId, Guid homeworkId);
    Task<Page<HomeworkModel>> GetHomeworksForStudentAsync(Guid studentId, int skip = 0, int take = 15, bool? pendingOnly = null);
    Task<HomeworkSubmissionModel?> GetMySubmissionAsync(Guid studentId, Guid homeworkId);
}
