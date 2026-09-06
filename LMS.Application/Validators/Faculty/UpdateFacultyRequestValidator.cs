using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Faculty;

public class UpdateFacultyRequestValidator : AbstractValidator<UpdateFacultyRequest>
{
    public UpdateFacultyRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.BasePrice)
            .NotNull();
    }
}
