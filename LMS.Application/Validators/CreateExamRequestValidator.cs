using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators;

public class CreateExamRequestValidator : AbstractValidator<CreateExamRequest>
{
    public CreateExamRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().MaximumLength(200);
        RuleFor(request => request.GroupId).NotEqual(Guid.Empty);
    }
}
