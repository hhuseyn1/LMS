using LMS.Application.Validators.Quiz;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Services;

namespace LMS.Tests;

public class QuizTests
{
    private static SaveQuizRequest Valid() => new()
    {
        Title = "Week 5",
        Topic = "Arrays",
        GroupId = Guid.NewGuid(),
        Questions =
        [
            new SaveQuizQuestionRequest { Text = "2 + 2?", Options = ["3", "4"], CorrectOptionIndex = 1, TimeLimitSeconds = 20 },
        ],
    };

    [Fact]
    public void ValidQuiz_Passes() => Assert.True(new SaveQuizRequestValidator().Validate(Valid()).IsValid);

    [Fact]
    public void QuizWithoutQuestions_Fails()
    {
        var request = Valid();
        request.Questions = [];
        Assert.False(new SaveQuizRequestValidator().Validate(request).IsValid);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void CorrectOptionOutOfRange_Fails(int index)
    {
        var request = Valid();
        request.Questions![0].CorrectOptionIndex = index;
        Assert.False(new SaveQuizRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void TooManyOptions_Fails()
    {
        var request = Valid();
        request.Questions![0].Options = ["a", "b", "c", "d", "e"];
        Assert.False(new SaveQuizRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void EmptyOption_Fails()
    {
        var request = Valid();
        request.Questions![0].Options = ["a", " "];
        Assert.False(new SaveQuizRequestValidator().Validate(request).IsValid);
    }

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(10, 750)]
    [InlineData(20, 500)]
    [InlineData(25, 500)]
    public void FasterCorrectAnswersScoreMore(int seconds, int expected) =>
        Assert.Equal(expected, QuizService.ScoreFor(TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(20)));
}
