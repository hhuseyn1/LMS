using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IAcademicLeaveService
{
    Task<AcademicLeaveModel[]> GetLeavesAsync(Guid studentId);
    Task<AcademicLeaveModel> GrantLeaveAsync(Guid studentId, GrantAcademicLeaveRequest request, Guid grantedById);
    Task EndLeaveAsync(Guid studentId, Guid leaveId);
}
