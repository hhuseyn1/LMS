using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IGroupService
{
    Task<Page<GroupModel>> GetGroupsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false, Guid? facultyId = null);
    Task<GroupModel> GetGroupByIdAsync(Guid groupId, Guid callerId, Roles callerRole);
    Task<GroupModel> GetGroupByStudentIdAsync(Guid studentId);
    Task<Page<GroupModel>> GetTeacherGroupsAsync(Guid teacherId, int skip = 0, int take = 15);
    Task<GroupModel> GetTeacherGroupByIdAsync(Guid teacherId, Guid groupId);
    Task<Page<StudentModel>> GetGroupStudentsAsync(Guid groupId, Guid callerId, Roles callerRole, int skip = 0, int take = 15, string? search = null, string? orderBy = null, bool isDescending = false);
    Task CreateGroupAsync(CreateGroupRequest request);
    Task UpdateGroupAsync(Guid groupId, UpdateGroupRequest request);
    Task DeleteGroupAsync(Guid groupId);
    Task AddTeacherToGroupAsync(Guid groupId, Guid teacherId);
    Task RemoveTeacherFromGroupAsync(Guid groupId, Guid teacherId, Guid? replacementTeacherId = null);
    Task EnsureTeacherInGroupAsync(Guid teacherId, Guid groupId);

    Task UpdateGroupSettingsAsync(Guid groupId, UpdateGroupSettingsRequest request);
}
