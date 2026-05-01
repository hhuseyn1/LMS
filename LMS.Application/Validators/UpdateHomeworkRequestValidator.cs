using FluentValidation;
using LMS.Application.Models.Requests;

namespace LMS.Application.Validators;

public class UpdateHomeworkRequestValidator : AbstractValidator<UpdateHomeworkRequest>
{
    public UpdateHomeworkRequestValidator()
    {
        When(request => request.Title is not null, () =>
        {
            RuleFor(request => request.Title!).NotEmpty().MaximumLength(200);
        });

        When(request => request.File is not null, () =>
        {
            RuleFor(request => request.FileName).NotEmpty();
        });
    }
}
