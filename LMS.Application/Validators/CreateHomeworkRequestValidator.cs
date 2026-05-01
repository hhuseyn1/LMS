using FluentValidation;
using LMS.Application.Models.Requests;

namespace LMS.Application.Validators;

public class CreateHomeworkRequestValidator : AbstractValidator<CreateHomeworkRequest>
{
    public CreateHomeworkRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().MaximumLength(200);
        RuleFor(request => request.File).NotNull();
        RuleFor(request => request.FileName).NotEmpty();
        RuleFor(request => request.Deadline).NotNull();
        RuleFor(request => request.GroupId).NotNull().NotEqual(Guid.Empty);
    }
}
