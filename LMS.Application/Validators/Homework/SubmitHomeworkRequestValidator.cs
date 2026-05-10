using FluentValidation;
using LMS.Application.Models.Requests;

namespace LMS.Application.Validators.Homework;

public class SubmitHomeworkRequestValidator : AbstractValidator<SubmitHomeworkRequest>
{
    public SubmitHomeworkRequestValidator()
    {
        RuleFor(request => request.File).NotNull();
        RuleFor(request => request.FileName).NotEmpty();
    }
}
