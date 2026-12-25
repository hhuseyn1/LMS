using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IQuizService
{
    // Authoring (teacher)
    Task<QuizModel[]> GetQuizzesForTeacherAsync(Guid teacherId, Guid? groupId = null);
    Task<QuizDetailModel> GetQuizAsync(Guid quizId, Guid teacherId);
    Task<Guid> CreateQuizAsync(SaveQuizRequest request, Guid teacherId);
    Task UpdateQuizAsync(Guid quizId, SaveQuizRequest request, Guid teacherId);
    Task DeleteQuizAsync(Guid quizId, Guid teacherId);

    // Sessions
    /// <summary>Opens a live session for the quiz, or returns the one that is already open.</summary>
    Task<Guid> StartSessionAsync(Guid quizId, Guid teacherId);
    Task<LiveQuizSessionModel[]> GetLiveSessionsForStudentAsync(Guid studentId);

    // Live play (called from the hub)
    Task EnsureHostAsync(Guid sessionId, Guid teacherId);
    Task<QuizSessionStateModel> GetHostStateAsync(Guid sessionId);
    Task<QuizSessionStateModel> GetPlayerStateAsync(Guid sessionId, Guid? studentId = null);
    /// <summary>Students who joined the session and are not blocked.</summary>
    Task<Guid[]> GetActivePlayerIdsAsync(Guid sessionId);
    Task<QuizParticipantModel> JoinAsync(Guid sessionId, Guid studentId);
    Task NextQuestionAsync(Guid sessionId, Guid teacherId);
    Task RevealAsync(Guid sessionId, Guid teacherId);
    Task EndAsync(Guid sessionId, Guid teacherId);
    Task<QuizAnswerResultModel> SubmitAnswerAsync(Guid sessionId, Guid studentId, Guid questionId, int optionIndex);
    Task<QuizViolationResultModel> ReportViolationAsync(Guid sessionId, Guid studentId);
    Task<QuizParticipantModel> SetBlockedAsync(Guid sessionId, Guid participantId, bool blocked, Guid teacherId);
}
