using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IStudentService
{
    Task<Page<StudentModel>> GetStudentsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false, Guid? facultyId = null);

    Task<StudentModel> GetStudentByIdAsync(Guid studentId, Guid callerId, Roles callerRole);

    Task<StudentModel[]> GetMyStudentsAsync(Guid teacherUserId);

    Task CreateStudentAsync(CreateStudentRequest request, Guid createdById);

    Task UpdateStudentAsync(Guid studentId, UpdateStudentRequest request, Guid callerId, Roles callerRole);

    Task DeleteStudentAsync(Guid studentId, Guid callerId, bool cancelPendingPayments = false, string? cancelReason = null);

    Task ReactivateStudentAsync(string email, string newPassword);

    Task AssignStudentToGroupAsync(Guid studentId, Guid groupId);

    Task RemoveStudentFromGroupAsync(Guid studentId);

    Task<Guid> GetDefaultGroupIdForNewEnrollmentAsync();

    Task RecordGraduationAsync(Guid studentId);

    Task<GroupHistoryItemModel[]> GetGroupHistoryAsync(Guid studentId);

    Task<GraduationSnapshotModel> GetGraduationSnapshotAsync(Guid studentId);

    Task<GradeAuditModel[]> GetGradeHistoryAsync(Guid studentId);
    Task<StudentRankingModel[]> GetGroupRankingAsync(Guid groupId);
    Task<StudentRankingModel[]> GetGroupRankingForCallerAsync(Guid groupId, Guid callerId, Roles callerRole);
    Task<StudentRankingModel[]> GetFacultyRankingAsync(Guid facultyId);
    Task<MyRankingModel> GetMyRankingAsync(Guid studentId);
    Task<StudentRankingModel[]> GetMyGroupRankingAsync(Guid studentId);
    Task<StudentRankingModel[]> GetMyFacultyRankingAsync(Guid studentId);
    Task<PointsHistoryItemModel[]> GetPointsHistoryAsync(Guid studentId);
    Task<Page<StudentWatchlistItemModel>> GetWatchlistAsync(Guid? groupId, int skip = 0, int take = 15);
    Task<Page<StudentWatchlistItemModel>> GetTeacherWatchlistAsync(Guid teacherId, int skip = 0, int take = 15);
}
