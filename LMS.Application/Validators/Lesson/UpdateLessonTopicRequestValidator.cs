using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Lesson;

public class UpdateLessonTopicRequestValidator : AbstractValidator<UpdateLessonTopicRequest>
{
    public UpdateLessonTopicRequestValidator()
    {
        RuleFor(request => request.Topic!)
            .NotEmpty()
            .When(request => request.Topic is not null);
    }
}
