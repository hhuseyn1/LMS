using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Track;

public class UpdateTrackRequestValidator : AbstractValidator<UpdateTrackRequest>
{
    public UpdateTrackRequestValidator()
    {
        RuleFor(request => request.Name!)
            .NotEmpty()
            .MaximumLength(200)
            .When(request => request.Name is not null);

        RuleFor(request => request.Description!)
            .MaximumLength(1000)
            .When(request => !string.IsNullOrWhiteSpace(request.Description));

        RuleForEach(request => request.CourseIds)
            .NotEqual(Guid.Empty).WithMessage("Select a valid course.");

        RuleFor(request => request.CourseIds)
            .Must(ids => ids.Distinct().Count() == ids.Length)
            .WithMessage("A course can appear at most once in a track.");
    }
}
