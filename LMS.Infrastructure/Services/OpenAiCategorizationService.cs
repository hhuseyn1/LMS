using LMS.Application.Interfaces;
using LMS.Domain.Enums;
using LMS.Infrastructure.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;

namespace LMS.Infrastructure.Services;

public class OpenAiCategorizationService : IAiCategorizationService
{
    private readonly OpenAiSettings _settings;
    private readonly ILogger<OpenAiCategorizationService> _logger;

    private static readonly Dictionary<string, SupportCategory> _categoryMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TechnicalError"] = SupportCategory.TechnicalError,
        ["AboutTeacher"] = SupportCategory.AboutTeacher,
        ["AboutLesson"] = SupportCategory.AboutLesson,
        ["AboutCourse"] = SupportCategory.AboutCourse,
        ["AboutAnotherStudent"] = SupportCategory.AboutAnotherStudent,
        ["Other"] = SupportCategory.Other,
    };

    public OpenAiCategorizationService(IOptions<OpenAiSettings> settings, ILogger<OpenAiCategorizationService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<SupportCategory> CategorizeAsync(string title, string message)
    {
        try
        {
            var client = new OpenAIClient(_settings.ApiKey);
            var chatClient = client.GetChatClient(_settings.Model);

            var prompt = $"""
                You are a support ticket classifier for a Learning Management System (LMS).
                Classify the following support ticket into EXACTLY ONE of these categories:
                - TechnicalError: Technical issues, bugs, system errors, login problems
                - AboutTeacher: Complaints or feedback about a teacher's behavior or teaching
                - AboutLesson: Issues related to a specific lesson content or schedule
                - AboutCourse: Issues related to a course, curriculum, or materials
                - AboutAnotherStudent: Issues involving another student's behavior
                - Other: Anything that doesn't fit the categories above

                Title: {title}
                Message: {message}

                Respond with ONLY the category name, nothing else.
                """;

            var response = await chatClient.CompleteChatAsync(
            [
                ChatMessage.CreateUserMessage(prompt)
            ]);

            var result = response.Value.Content[0].Text.Trim();
            return _categoryMap.TryGetValue(result, out var category) ? category : SupportCategory.Other;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "OpenAI categorization failed for ticket '{Title}', defaulting to Other", title);
            return SupportCategory.Other;
        }
    }
}
