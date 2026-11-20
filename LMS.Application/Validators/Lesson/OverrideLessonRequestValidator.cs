using LMS.Application.Constants;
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
        RuleFor(request => request.Duration).GreaterThan(TimeSpan.Zero).LessThanOrEqualTo(TimeSpan.FromHours(8));
        RuleFor(request => request.StartTime).GreaterThanOrEqualTo(TimeSpan.Zero).LessThan(TimeSpan.FromDays(1));
        RuleFor(request => request.Date).NotEqual(default(DateOnly)).WithMessage("A date is required.");
        RuleFor(request => request.SubstituteTeacherId!.Value).NotEqual(Guid.Empty).When(request => request.SubstituteTeacherId.HasValue);
        RuleFor(request => request.Note!).MaximumLength(FieldLimits.LessonNote).When(request => request.Note is not null);
    }
}
