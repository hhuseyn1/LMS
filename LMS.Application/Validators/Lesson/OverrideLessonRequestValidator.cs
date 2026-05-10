using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Lesson;

public class OverrideLessonRequestValidator : AbstractValidator<OverrideLessonRequest>
{
    public OverrideLessonRequestValidator()
    {
        RuleFor(request => request.GroupId).NotEqual(Guid.Empty);
        RuleFor(request => request.MainTeacherId).NotEqual(Guid.Empty);
        RuleFor(request => request.RoomId).GreaterThan(0);
        RuleFor(request => request.Duration).GreaterThan(TimeSpan.Zero);
    }
}
