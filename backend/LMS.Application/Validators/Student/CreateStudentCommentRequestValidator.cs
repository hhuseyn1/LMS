using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Student;

public class CreateStudentCommentRequestValidator : AbstractValidator<CreateStudentCommentRequest>
{
    public CreateStudentCommentRequestValidator()
    {
        RuleFor(request => request.Content)
            .NotEmpty()
            .WithMessage("Comment content cannot be empty.")
            .MaximumLength(FieldLimits.StudentComment);
    }
}
