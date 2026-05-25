using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface ITeacherReviewService
{
    Task<PendingReviewModel[]> GetPendingAsync(Guid studentId);
    Task SubmitAsync(SubmitTeacherReviewRequest request, Guid studentId);
    Task<TeacherReviewModel[]> GetAllAsync();
    Task<TeacherRatingModel[]> GetRatingsAsync();
}
