using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface ITeacherReviewService
{
    Task<PendingReviewModel[]> GetPendingAsync(Guid studentId);
    Task SubmitAsync(SubmitTeacherReviewRequest request, Guid studentId);
    Task<Page<TeacherReviewModel>> GetAllAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false);
    Task<TeacherRatingModel[]> GetRatingsAsync();
}
