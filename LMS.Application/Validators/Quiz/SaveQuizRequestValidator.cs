using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Quiz;

public class SaveQuizRequestValidator : AbstractValidator<SaveQuizRequest>
{
    public const int MaxQuestions = 50;
    public const int MinOptions = 2;
    public const int MaxOptions = 4;
    public const int MinTimeLimitSeconds = 5;
    public const int MaxTimeLimitSeconds = 300;

    public SaveQuizRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().MaximumLength(200);
        RuleFor(request => request.Topic).NotEmpty().MaximumLength(200);
        RuleFor(request => request.GroupId).NotEqual(Guid.Empty).WithMessage("Choose a group.");
        RuleFor(request => request.Questions)
            .NotEmpty().WithMessage("Add at least one question.")
            .Must(questions => questions is null || questions.Count <= MaxQuestions)
            .WithMessage($"A quiz can have at most {MaxQuestions} questions.");
        RuleForEach(request => request.Questions).SetValidator(new SaveQuizQuestionRequestValidator());
    }
}

public class SaveQuizQuestionRequestValidator : AbstractValidator<SaveQuizQuestionRequest>
{
    public SaveQuizQuestionRequestValidator()
    {
        RuleFor(question => question.Text).NotEmpty().WithMessage("Every question needs text.").MaximumLength(1000);
        RuleFor(question => question.Options)
            .NotNull()
            .Must(options => options is not null && options.Count is >= SaveQuizRequestValidator.MinOptions and <= SaveQuizRequestValidator.MaxOptions)
            .WithMessage($"Every question needs {SaveQuizRequestValidator.MinOptions} to {SaveQuizRequestValidator.MaxOptions} answer options.");
        RuleForEach(question => question.Options)
            .NotEmpty().WithMessage("Answer options cannot be empty.")
            .MaximumLength(200);
        RuleFor(question => question.CorrectOptionIndex)
            .Must((question, index) => question.Options is not null && index >= 0 && index < question.Options.Count)
            .WithMessage("Mark the correct answer for every question.");
        RuleFor(question => question.TimeLimitSeconds)
            .InclusiveBetween(SaveQuizRequestValidator.MinTimeLimitSeconds, SaveQuizRequestValidator.MaxTimeLimitSeconds);
    }
}
