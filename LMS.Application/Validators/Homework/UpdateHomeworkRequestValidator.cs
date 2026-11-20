using LMS.Application.Constants;
using FluentValidation;
using LMS.Application.Models.Requests;

namespace LMS.Application.Validators.Homework;

public class UpdateHomeworkRequestValidator : AbstractValidator<UpdateHomeworkRequest>
{
    public UpdateHomeworkRequestValidator()
    {
        When(request => request.Title is not null, () =>
        {
            RuleFor(request => request.Title!).NotEmpty().MaximumLength(200);
        });

        RuleFor(request => request.Comment!).MaximumLength(FieldLimits.HomeworkComment).When(request => request.Comment is not null);
        When(request => request.File is not null, () =>
        {
            RuleFor(request => request.FileName).NotEmpty();
        });

        RuleFor(request => request.Deadline)
            .Must(deadline => !deadline.HasValue || deadline.Value.Date >= DateTime.UtcNow.Date)
            .WithMessage("Deadline cannot be in the past.");
    }
}
