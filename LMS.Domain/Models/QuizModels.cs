using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class QuizModel
{
    [JsonPropertyName("Id")] public Guid Id { get; set; }
    [JsonPropertyName("Title")] public string Title { get; set; } = string.Empty;
    [JsonPropertyName("Topic")] public string Topic { get; set; } = string.Empty;
    [JsonPropertyName("GroupId")] public Guid GroupId { get; set; }
    [JsonPropertyName("GroupName")] public string? GroupName { get; set; }
    [JsonPropertyName("QuestionCount")] public int QuestionCount { get; set; }
    [JsonPropertyName("Created")] public DateTime Created { get; set; }
    /// <summary>The session that is open right now, if any, so the teacher can return to it.</summary>
    [JsonPropertyName("ActiveSessionId")] public Guid? ActiveSessionId { get; set; }
    [JsonPropertyName("LastRunAt")] public DateTime? LastRunAt { get; set; }
}

public class QuizDetailModel : QuizModel
{
    [JsonPropertyName("Questions")] public QuizQuestionModel[] Questions { get; set; } = [];
}

public class QuizQuestionModel
{
    [JsonPropertyName("Id")] public Guid Id { get; set; }
    [JsonPropertyName("Text")] public string Text { get; set; } = string.Empty;
    [JsonPropertyName("Options")] public string[] Options { get; set; } = [];
    [JsonPropertyName("CorrectOptionIndex")] public int CorrectOptionIndex { get; set; }
    [JsonPropertyName("TimeLimitSeconds")] public int TimeLimitSeconds { get; set; }
}

/// <summary>A live session a student can join.</summary>
public class LiveQuizSessionModel
{
    [JsonPropertyName("SessionId")] public Guid SessionId { get; set; }
    [JsonPropertyName("QuizTitle")] public string QuizTitle { get; set; } = string.Empty;
    [JsonPropertyName("Topic")] public string Topic { get; set; } = string.Empty;
    [JsonPropertyName("TeacherName")] public string TeacherName { get; set; } = string.Empty;
    [JsonPropertyName("Status")] public string Status { get; set; } = string.Empty;
    [JsonPropertyName("StartedAt")] public DateTime StartedAt { get; set; }
    [JsonPropertyName("IsBlocked")] public bool IsBlocked { get; set; }
}

/// <summary>Snapshot of a live session. Hosts get every participant; players get the leaderboard and their own entry.</summary>
public class QuizSessionStateModel
{
    [JsonPropertyName("SessionId")] public Guid SessionId { get; set; }
    [JsonPropertyName("QuizId")] public Guid QuizId { get; set; }
    [JsonPropertyName("QuizTitle")] public string QuizTitle { get; set; } = string.Empty;
    [JsonPropertyName("Topic")] public string Topic { get; set; } = string.Empty;
    [JsonPropertyName("Status")] public string Status { get; set; } = string.Empty;
    [JsonPropertyName("QuestionIndex")] public int QuestionIndex { get; set; }
    [JsonPropertyName("QuestionCount")] public int QuestionCount { get; set; }
    [JsonPropertyName("Question")] public QuizLiveQuestionModel? Question { get; set; }
    [JsonPropertyName("AnsweredCount")] public int AnsweredCount { get; set; }
    [JsonPropertyName("PlayerCount")] public int PlayerCount { get; set; }
    /// <summary>How many times a student may leave the quiz screen; reaching it alerts the teacher.</summary>
    [JsonPropertyName("ExitLimit")] public int ExitLimit { get; set; }
    [JsonPropertyName("ServerTime")] public DateTime ServerTime { get; set; }
    [JsonPropertyName("Leaderboard")] public QuizLeaderboardEntryModel[] Leaderboard { get; set; } = [];
    /// <summary>Host only.</summary>
    [JsonPropertyName("Participants")] public QuizParticipantModel[]? Participants { get; set; }
    /// <summary>Player only: the caller's own entry.</summary>
    [JsonPropertyName("Me")] public QuizParticipantModel? Me { get; set; }
}

public class QuizLiveQuestionModel
{
    [JsonPropertyName("Id")] public Guid Id { get; set; }
    [JsonPropertyName("Text")] public string Text { get; set; } = string.Empty;
    [JsonPropertyName("Options")] public string[] Options { get; set; } = [];
    [JsonPropertyName("TimeLimitSeconds")] public int TimeLimitSeconds { get; set; }
    [JsonPropertyName("StartedAt")] public DateTime StartedAt { get; set; }
    [JsonPropertyName("EndsAt")] public DateTime EndsAt { get; set; }
    /// <summary>Only sent once the answer is revealed.</summary>
    [JsonPropertyName("CorrectOptionIndex")] public int? CorrectOptionIndex { get; set; }
    /// <summary>Only sent once the answer is revealed: how many players picked each option.</summary>
    [JsonPropertyName("OptionCounts")] public int[]? OptionCounts { get; set; }
}

public class QuizLeaderboardEntryModel
{
    [JsonPropertyName("ParticipantId")] public Guid ParticipantId { get; set; }
    [JsonPropertyName("Name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("Score")] public int Score { get; set; }
    /// <summary>Points earned on the current question.</summary>
    [JsonPropertyName("LastPoints")] public int LastPoints { get; set; }
    [JsonPropertyName("Rank")] public int Rank { get; set; }
}

public class QuizParticipantModel
{
    [JsonPropertyName("Id")] public Guid Id { get; set; }
    [JsonPropertyName("StudentId")] public Guid StudentId { get; set; }
    [JsonPropertyName("Name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("Score")] public int Score { get; set; }
    [JsonPropertyName("Violations")] public int Violations { get; set; }
    [JsonPropertyName("IsBlocked")] public bool IsBlocked { get; set; }
    [JsonPropertyName("HasAnswered")] public bool HasAnswered { get; set; }
    /// <summary>Player only: the option the caller picked for the current question.</summary>
    [JsonPropertyName("AnswerIndex")] public int? AnswerIndex { get; set; }
    [JsonPropertyName("JoinedAt")] public DateTime JoinedAt { get; set; }
}

public class QuizAnswerResultModel
{
    public QuizParticipantModel Participant { get; set; } = null!;
    public int AnsweredCount { get; set; }
    public int PlayerCount { get; set; }
    /// <summary>Every active player has answered, so the question was closed.</summary>
    public bool AutoRevealed { get; set; }
}

public class QuizViolationResultModel
{
    [JsonPropertyName("Violations")] public int Violations { get; set; }
    [JsonPropertyName("ExitLimit")] public int ExitLimit { get; set; }
    [JsonPropertyName("Counted")] public bool Counted { get; set; }
    [JsonPropertyName("TeacherNotified")] public bool TeacherNotified { get; set; }
    [JsonIgnore] public QuizParticipantModel Participant { get; set; } = null!;
}
