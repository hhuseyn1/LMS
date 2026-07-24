using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Faculty;

// This is a full-replace PUT, not a partial patch: Name and BasePrice are both required on
// every call so an incomplete request fails fast with a 400 instead of silently nulling
// BasePrice (there's no "clear the price" feature to preserve, unlike Group's faculty/course).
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
