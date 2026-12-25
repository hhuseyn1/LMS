using LMS.Application.Interfaces;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.IdentityModel.Tokens.Jwt;

namespace LMS.API.Hubs;

/// <summary>
/// Live quiz sessions. The teacher (host) drives the questions; students (players) answer them.
/// Each session has a host group and one group per student, so updates can skip blocked students
/// and a single student can be told they were blocked.
/// </summary>
[Authorize(AuthenticationSchemes = "AuthScheme")]
public class QuizHub(IQuizService quizService, IAttemptTracker attemptTracker) : Hub
{
    private const int MaxReportsPerWindow = 30;
    private static readonly TimeSpan ReportWindow = TimeSpan.FromSeconds(30);

    public static string HostGroup(Guid sessionId) => $"quiz:{sessionId}:host";
    public static string StudentGroup(Guid sessionId, Guid studentId) => $"quiz:{sessionId}:student:{studentId}";

    // ---------- Host ----------

    public async Task<QuizSessionStateModel> HostSession(Guid sessionId)
    {
        var teacherId = RequireRole(Roles.Teacher);
        await Run(() => quizService.EnsureHostAsync(sessionId, teacherId));
        await Groups.AddToGroupAsync(Context.ConnectionId, HostGroup(sessionId));
        return await quizService.GetHostStateAsync(sessionId);
    }

    public async Task NextQuestion(Guid sessionId)
    {
        var teacherId = RequireRole(Roles.Teacher);
        await Run(() => quizService.NextQuestionAsync(sessionId, teacherId));
        await BroadcastStateAsync(sessionId);
    }

    public async Task RevealAnswer(Guid sessionId)
    {
        var teacherId = RequireRole(Roles.Teacher);
        await Run(() => quizService.RevealAsync(sessionId, teacherId));
        await BroadcastStateAsync(sessionId);
    }

    public async Task EndSession(Guid sessionId)
    {
        var teacherId = RequireRole(Roles.Teacher);
        await Run(() => quizService.EndAsync(sessionId, teacherId));
        await BroadcastStateAsync(sessionId);
    }

    public async Task SetBlocked(Guid sessionId, Guid participantId, bool blocked)
    {
        var teacherId = RequireRole(Roles.Teacher);
        var participant = await Run(() => quizService.SetBlockedAsync(sessionId, participantId, blocked, teacherId));

        await Clients.Group(StudentGroup(sessionId, participant.StudentId)).SendAsync("BlockChanged", blocked);
        await BroadcastStateAsync(sessionId);
    }

    // ---------- Player ----------

    public async Task<QuizSessionStateModel> JoinSession(Guid sessionId)
    {
        var studentId = RequireRole(Roles.Student);
        var participant = await Run(() => quizService.JoinAsync(sessionId, studentId));

        await Groups.AddToGroupAsync(Context.ConnectionId, StudentGroup(sessionId, studentId));

        await Clients.Group(HostGroup(sessionId)).SendAsync("ParticipantChanged", participant);
        return await quizService.GetPlayerStateAsync(sessionId, studentId);
    }

    public async Task SubmitAnswer(Guid sessionId, Guid questionId, int optionIndex)
    {
        var studentId = RequireRole(Roles.Student);
        var result = await Run(() => quizService.SubmitAnswerAsync(sessionId, studentId, questionId, optionIndex));

        if (result.AutoRevealed)
        {
            await BroadcastStateAsync(sessionId);
            return;
        }

        await Clients.Group(HostGroup(sessionId)).SendAsync("ParticipantChanged", result.Participant);
        var players = await quizService.GetActivePlayerIdsAsync(sessionId);
        await Players(sessionId, players).SendAsync("AnswerCount", result.AnsweredCount, result.PlayerCount);
    }

    /// <summary>The student's page left fullscreen, lost focus or was hidden.</summary>
    public async Task<QuizViolationResultModel> ReportExit(Guid sessionId)
    {
        var studentId = RequireRole(Roles.Student);
        if (await attemptTracker.AddAsync($"quiz-exit:{studentId}", 1, ReportWindow) > MaxReportsPerWindow)
            throw new HubException("Too many reports. Please wait a moment.");

        var result = await Run(() => quizService.ReportViolationAsync(sessionId, studentId));
        if (!result.Counted)
            return result;

        await Clients.Group(HostGroup(sessionId)).SendAsync("ParticipantChanged", result.Participant);
        if (result.TeacherNotified)
            await Clients.Group(HostGroup(sessionId)).SendAsync("StudentExited", result.Participant);

        return result;
    }

    // ---------- Helpers ----------

    private async Task BroadcastStateAsync(Guid sessionId)
    {
        var hostState = await quizService.GetHostStateAsync(sessionId);
        await Clients.Group(HostGroup(sessionId)).SendAsync("StateChanged", hostState);

        // Players hold their own entry from JoinSession and update it locally; the shared state is enough.
        var playerState = await quizService.GetPlayerStateAsync(sessionId);
        var players = hostState.Participants!.Where(participant => !participant.IsBlocked).Select(participant => participant.StudentId);
        await Players(sessionId, players).SendAsync("StateChanged", playerState);
    }

    private IClientProxy Players(Guid sessionId, IEnumerable<Guid> studentIds) =>
        Clients.Groups(studentIds.Select(studentId => StudentGroup(sessionId, studentId)).ToArray());

    private static async Task Run(Func<Task> action) => await Run(async () => { await action(); return true; });

    /// <summary>Turns domain errors into messages the client can show.</summary>
    private static async Task<T> Run<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (ParameterValidationException ex)
        {
            var message = ex.Message;
            var cut = message.LastIndexOf(" (parameter", StringComparison.Ordinal);
            throw new HubException(cut > 0 ? message[..cut] : message);
        }
        catch (NotFoundException)
        {
            throw new HubException("This quiz session no longer exists.");
        }
        catch (ForbiddenException)
        {
            throw new HubException("You do not have access to this quiz session.");
        }
    }

    private Guid RequireRole(Roles role)
    {
        var roleValue = Context.User?.Claims.FirstOrDefault(c => c.Type == "role")?.Value;
        if (!Enum.TryParse(roleValue, out Roles actual) || actual != role)
            throw new HubException("You do not have access to this quiz session.");

        var value = Context.User?.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(value, out var id) ? id : throw new HubException("Unauthorized");
    }
}
