using LMS.Application.Constants;
using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Lesson;

public class UpdateLessonTopicRequestValidator : AbstractValidator<UpdateLessonTopicRequest>
{
    public UpdateLessonTopicRequestValidator()
    {
        RuleFor(request => request.Topic!)
            .NotEmpty()
            .MaximumLength(FieldLimits.LessonTopic)
            .When(request => request.Topic is not null);
    }
}
