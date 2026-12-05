using LMS.Application.Constants;
using FluentValidation;
using LMS.Application.Models.Requests;

namespace LMS.Application.Validators.Homework;

public class CreateHomeworkRequestValidator : AbstractValidator<CreateHomeworkRequest>
{
    public CreateHomeworkRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().MaximumLength(200);
        RuleFor(request => request.Comment!).MaximumLength(FieldLimits.HomeworkComment).When(request => request.Comment is not null);
        RuleFor(request => request.File).NotNull();
        RuleFor(request => request.FileName).NotEmpty();
        RuleFor(request => request.Deadline)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Deadline is required.")
            .Must(deadline => deadline!.Value.Date >= DateTime.UtcNow.Date)
            .WithMessage("Deadline cannot be in the past.");
        RuleFor(request => request.GroupId).NotNull().NotEqual(Guid.Empty);
    }
}
