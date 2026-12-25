using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class QuizService(ApplicationDbContext context) : IQuizService
{
    /// <summary>Exits a student may make. The one that reaches this number alerts the teacher.</summary>
    public const int ExitLimit = 2;

    /// <summary>One Alt+Tab fires blur, visibility and fullscreen events together; count them once.</summary>
    private static readonly TimeSpan ViolationDebounce = TimeSpan.FromSeconds(3);

    /// <summary>Allowance for network delay after a question's timer runs out.</summary>
    private static readonly TimeSpan AnswerGrace = TimeSpan.FromSeconds(2);

    private readonly ApplicationDbContext _context = context;

    // ---------- Authoring ----------

    public async Task<QuizModel[]> GetQuizzesForTeacherAsync(Guid teacherId, Guid? groupId = null)
    {
        var query = _context.Quizzes.AsNoTracking().Where(quiz => quiz.TeacherId == teacherId);
        if (groupId is not null)
            query = query.Where(quiz => quiz.GroupId == groupId);

        return await query
            .OrderByDescending(quiz => quiz.Created)
            .Select(quiz => new QuizModel
            {
                Id = quiz.Id,
                Title = quiz.Title,
                Topic = quiz.Topic,
                GroupId = quiz.GroupId,
                GroupName = quiz.Group.Name,
                QuestionCount = quiz.Questions.Count,
                Created = quiz.Created,
                ActiveSessionId = quiz.Sessions
                    .Where(session => session.Status != QuizSessionStatus.Finished)
                    .Select(session => (Guid?)session.Id)
                    .FirstOrDefault(),
                LastRunAt = quiz.Sessions.Max(session => (DateTime?)session.StartedAt),
            })
            .ToArrayAsync();
    }

    public async Task<QuizDetailModel> GetQuizAsync(Guid quizId, Guid teacherId)
    {
        var quiz = await _context.Quizzes.AsNoTracking()
            .Include(quiz => quiz.Group)
            .Include(quiz => quiz.Questions)
            .FirstOrDefaultAsync(quiz => quiz.Id == quizId)
            ?? throw new QuizNotFoundException(quizId);

        if (quiz.TeacherId != teacherId)
            throw new ForbiddenException();

        return new QuizDetailModel
        {
            Id = quiz.Id,
            Title = quiz.Title,
            Topic = quiz.Topic,
            GroupId = quiz.GroupId,
            GroupName = quiz.Group.Name,
            QuestionCount = quiz.Questions.Count,
            Created = quiz.Created,
            Questions = quiz.Questions.OrderBy(question => question.Order).Select(question => new QuizQuestionModel
            {
                Id = question.Id,
                Text = question.Text,
                Options = [.. question.Options],
                CorrectOptionIndex = question.CorrectOptionIndex,
                TimeLimitSeconds = question.TimeLimitSeconds,
            }).ToArray(),
        };
    }

    public async Task<Guid> CreateQuizAsync(SaveQuizRequest request, Guid teacherId)
    {
        await EnsureTeachesGroupAsync(request.GroupId, teacherId);

        var quiz = new Quiz(request.Title!.Trim(), request.Topic!.Trim(), request.GroupId, teacherId);
        AddQuestions(quiz, request);
        _context.Quizzes.Add(quiz);
        await _context.SaveChangesAsync();
        return quiz.Id;
    }

    public async Task UpdateQuizAsync(Guid quizId, SaveQuizRequest request, Guid teacherId)
    {
        var quiz = await _context.Quizzes
            .Include(quiz => quiz.Questions)
            .FirstOrDefaultAsync(quiz => quiz.Id == quizId)
            ?? throw new QuizNotFoundException(quizId);

        if (quiz.TeacherId != teacherId)
            throw new ForbiddenException();

        if (await _context.QuizSessions.AnyAsync(session => session.QuizId == quizId && session.Status != QuizSessionStatus.Finished))
            throw new ParameterValidationException("Quiz", "End the live session before editing this quiz.");

        await EnsureTeachesGroupAsync(quiz.GroupId, teacherId);
        if (request.GroupId != quiz.GroupId)
            await EnsureTeachesGroupAsync(request.GroupId, teacherId);

        // Replacing questions drops per-question answers of earlier runs; their final scores stay on the participants.
        quiz.Title = request.Title!.Trim();
        quiz.Topic = request.Topic!.Trim();
        quiz.GroupId = request.GroupId;
        _context.QuizQuestions.RemoveRange(quiz.Questions);
        quiz.Questions.Clear();
        AddQuestions(quiz, request);

        await _context.SaveChangesAsync();
    }

    public async Task DeleteQuizAsync(Guid quizId, Guid teacherId)
    {
        var quiz = await _context.Quizzes.FirstOrDefaultAsync(quiz => quiz.Id == quizId)
            ?? throw new QuizNotFoundException(quizId);

        if (quiz.TeacherId != teacherId)
            throw new ForbiddenException();

        _context.Quizzes.Remove(quiz);
        await _context.SaveChangesAsync();
    }

    // ---------- Sessions ----------

    public async Task<Guid> StartSessionAsync(Guid quizId, Guid teacherId)
    {
        var quiz = await _context.Quizzes.AsNoTracking()
            .Where(quiz => quiz.Id == quizId)
            .Select(quiz => new { quiz.TeacherId, quiz.GroupId, Questions = quiz.Questions.Count })
            .FirstOrDefaultAsync()
            ?? throw new QuizNotFoundException(quizId);

        if (quiz.TeacherId != teacherId)
            throw new ForbiddenException();

        await EnsureTeachesGroupAsync(quiz.GroupId, teacherId);

        if (quiz.Questions == 0)
            throw new ParameterValidationException("Quiz", "Add questions before starting a session.");

        var open = await _context.QuizSessions.AsNoTracking()
            .Where(session => session.QuizId == quizId && session.Status != QuizSessionStatus.Finished)
            .Select(session => (Guid?)session.Id)
            .FirstOrDefaultAsync();
        if (open is not null)
            return open.Value;

        var session = new QuizSession
        {
            QuizId = quizId,
            TeacherId = teacherId,
            Status = QuizSessionStatus.Lobby,
            StartedAt = DateTime.UtcNow,
        };
        _context.QuizSessions.Add(session);
        await _context.SaveChangesAsync();
        return session.Id;
    }

    public async Task<LiveQuizSessionModel[]> GetLiveSessionsForStudentAsync(Guid studentId)
    {
        var groupId = await _context.Students.AsNoTracking()
            .Where(student => student.Id == studentId)
            .Select(student => student.GroupId)
            .FirstOrDefaultAsync();

        if (groupId is null)
            return [];

        return await _context.QuizSessions.AsNoTracking()
            .Where(session => session.Quiz.GroupId == groupId && session.Status != QuizSessionStatus.Finished)
            .OrderByDescending(session => session.StartedAt)
            .Select(session => new LiveQuizSessionModel
            {
                SessionId = session.Id,
                QuizTitle = session.Quiz.Title,
                Topic = session.Quiz.Topic,
                TeacherName = session.Teacher.Name + " " + session.Teacher.Surname,
                Status = session.Status.ToString(),
                StartedAt = session.StartedAt,
                IsBlocked = session.Participants.Any(participant => participant.StudentId == studentId && participant.IsBlocked),
            })
            .ToArrayAsync();
    }

    // ---------- Live play ----------

    public async Task EnsureHostAsync(Guid sessionId, Guid teacherId)
    {
        var session = await _context.QuizSessions.AsNoTracking()
            .Where(session => session.Id == sessionId)
            .Select(session => new { session.TeacherId, session.Quiz.GroupId })
            .FirstOrDefaultAsync()
            ?? throw new QuizSessionNotFoundException(sessionId);

        if (session.TeacherId != teacherId)
            throw new ForbiddenException();

        // The teacher may have been taken off the group since the session started.
        await EnsureTeachesGroupAsync(session.GroupId, teacherId);
    }

    public async Task<QuizSessionStateModel> GetHostStateAsync(Guid sessionId)
    {
        var (state, participants, answers) = await LoadStateAsync(sessionId);
        state.Participants = participants
            .OrderByDescending(participant => participant.Score)
            .ThenBy(participant => participant.Student.Name)
            .Select(participant => ToModel(participant, answers))
            .ToArray();
        return state;
    }

    public async Task<QuizSessionStateModel> GetPlayerStateAsync(Guid sessionId, Guid? studentId = null)
    {
        var (state, participants, answers) = await LoadStateAsync(sessionId);
        if (studentId is not null)
        {
            var me = participants.FirstOrDefault(participant => participant.StudentId == studentId);
            if (me is not null)
                state.Me = ToModel(me, answers, includeAnswer: true);
        }
        return state;
    }

    public async Task<Guid[]> GetActivePlayerIdsAsync(Guid sessionId)
    {
        return await _context.QuizParticipants.AsNoTracking()
            .Where(participant => participant.SessionId == sessionId && !participant.IsBlocked)
            .Select(participant => participant.StudentId)
            .ToArrayAsync();
    }

    public async Task<QuizParticipantModel> JoinAsync(Guid sessionId, Guid studentId)
    {
        var session = await _context.QuizSessions.AsNoTracking()
            .Where(session => session.Id == sessionId)
            .Select(session => new { session.Status, session.Quiz.GroupId })
            .FirstOrDefaultAsync()
            ?? throw new QuizSessionNotFoundException(sessionId);

        var studentGroupId = await _context.Students.AsNoTracking()
            .Where(student => student.Id == studentId)
            .Select(student => student.GroupId)
            .FirstOrDefaultAsync();

        if (studentGroupId != session.GroupId)
            throw new ForbiddenException();

        var participant = await _context.QuizParticipants
            .Include(participant => participant.Student)
            .FirstOrDefaultAsync(participant => participant.SessionId == sessionId && participant.StudentId == studentId);

        if (participant is null)
        {
            if (session.Status == QuizSessionStatus.Finished)
                throw new ParameterValidationException("Session", "This quiz has already ended.");

            participant = new QuizParticipant
            {
                SessionId = sessionId,
                StudentId = studentId,
                JoinedAt = DateTime.UtcNow,
            };
            _context.QuizParticipants.Add(participant);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // A second tab joined at the same moment; use the row it created.
                _context.ChangeTracker.Clear();
            }

            participant = await _context.QuizParticipants
                .Include(participant => participant.Student)
                .FirstAsync(participant => participant.SessionId == sessionId && participant.StudentId == studentId);
        }

        return ToModel(participant, await CurrentAnswersAsync(sessionId), includeAnswer: true);
    }

    public async Task NextQuestionAsync(Guid sessionId, Guid teacherId)
    {
        var session = await LoadHostedSessionAsync(sessionId, teacherId);
        if (session.Status is QuizSessionStatus.Finished)
            throw new ParameterValidationException("Session", "This quiz has already ended.");
        if (session.Status is QuizSessionStatus.Question)
            throw new ParameterValidationException("Session", "Reveal the answer before moving on.");

        var count = await _context.QuizQuestions.CountAsync(question => question.QuizId == session.QuizId);
        var next = session.CurrentQuestionIndex + 1;

        if (next >= count)
        {
            session.Status = QuizSessionStatus.Finished;
            session.EndedAt = DateTime.UtcNow;
        }
        else
        {
            session.CurrentQuestionIndex = next;
            session.Status = QuizSessionStatus.Question;
            session.QuestionStartedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
    }

    public async Task RevealAsync(Guid sessionId, Guid teacherId)
    {
        var session = await LoadHostedSessionAsync(sessionId, teacherId);
        if (session.Status != QuizSessionStatus.Question)
            return; // Already revealed (the timer and the last answer can both trigger it).

        session.Status = QuizSessionStatus.Reveal;
        await _context.SaveChangesAsync();
    }

    public async Task EndAsync(Guid sessionId, Guid teacherId)
    {
        var session = await LoadHostedSessionAsync(sessionId, teacherId);
        if (session.Status == QuizSessionStatus.Finished)
            return;

        session.Status = QuizSessionStatus.Finished;
        session.EndedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    public async Task<QuizAnswerResultModel> SubmitAnswerAsync(Guid sessionId, Guid studentId, Guid questionId, int optionIndex)
    {
        var session = await _context.QuizSessions.FirstOrDefaultAsync(session => session.Id == sessionId)
            ?? throw new QuizSessionNotFoundException(sessionId);

        if (session.Status != QuizSessionStatus.Question)
            throw new ParameterValidationException("Answer", "This question is closed.");

        var question = await CurrentQuestionAsync(session)
            ?? throw new ParameterValidationException("Answer", "This question is closed.");

        if (question.Id != questionId)
            throw new ParameterValidationException("Answer", "This question is closed.");

        if (optionIndex < 0 || optionIndex >= question.Options.Count)
            throw new ParameterValidationException("Answer", "Choose one of the options.");

        var participant = await _context.QuizParticipants
            .Include(participant => participant.Student)
            .FirstOrDefaultAsync(participant => participant.SessionId == sessionId && participant.StudentId == studentId)
            ?? throw new ForbiddenException();

        if (participant.IsBlocked)
            throw new ForbiddenException();

        var now = DateTime.UtcNow;
        var elapsed = now - session.QuestionStartedAt!.Value;
        var limit = TimeSpan.FromSeconds(question.TimeLimitSeconds);
        if (elapsed > limit + AnswerGrace)
            throw new ParameterValidationException("Answer", "Time is up for this question.");

        var isCorrect = optionIndex == question.CorrectOptionIndex;
        var points = isCorrect ? ScoreFor(elapsed, limit) : 0;

        _context.QuizAnswers.Add(new QuizAnswer
        {
            ParticipantId = participant.Id,
            QuestionId = question.Id,
            OptionIndex = optionIndex,
            IsCorrect = isCorrect,
            Points = points,
            AnsweredAt = now,
        });
        participant.Score += points;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new ParameterValidationException("Answer", "You have already answered this question.");
        }

        var activePlayers = await _context.QuizParticipants
            .CountAsync(other => other.SessionId == sessionId && !other.IsBlocked);
        var answered = await _context.QuizAnswers
            .CountAsync(answer => answer.QuestionId == question.Id && answer.Participant.SessionId == sessionId && !answer.Participant.IsBlocked);

        var autoRevealed = false;
        if (answered >= activePlayers)
        {
            session.Status = QuizSessionStatus.Reveal;
            await _context.SaveChangesAsync();
            autoRevealed = true;
        }

        var answers = new Dictionary<Guid, QuizAnswer> { [participant.Id] = new() { OptionIndex = optionIndex, Points = points } };
        return new QuizAnswerResultModel
        {
            Participant = ToModel(participant, answers),
            AnsweredCount = answered,
            PlayerCount = activePlayers,
            AutoRevealed = autoRevealed,
        };
    }

    public async Task<QuizViolationResultModel> ReportViolationAsync(Guid sessionId, Guid studentId)
    {
        var participant = await _context.QuizParticipants
            .Include(participant => participant.Student)
            .Include(participant => participant.Session)
            .FirstOrDefaultAsync(participant => participant.SessionId == sessionId && participant.StudentId == studentId)
            ?? throw new ForbiddenException();

        var now = DateTime.UtcNow;
        var counted = participant.Session.Status != QuizSessionStatus.Finished
            && !participant.IsBlocked
            && (participant.LastViolationAt is null || now - participant.LastViolationAt.Value > ViolationDebounce);

        if (counted)
        {
            participant.Violations++;
            participant.LastViolationAt = now;
            await _context.SaveChangesAsync();
        }

        return new QuizViolationResultModel
        {
            Violations = participant.Violations,
            ExitLimit = ExitLimit,
            Counted = counted,
            TeacherNotified = counted && participant.Violations >= ExitLimit,
            Participant = ToModel(participant, await CurrentAnswersAsync(sessionId)),
        };
    }

    public async Task<QuizParticipantModel> SetBlockedAsync(Guid sessionId, Guid participantId, bool blocked, Guid teacherId)
    {
        await EnsureHostAsync(sessionId, teacherId);

        var participant = await _context.QuizParticipants
            .Include(participant => participant.Student)
            .FirstOrDefaultAsync(participant => participant.Id == participantId && participant.SessionId == sessionId)
            ?? throw new ForbiddenException();

        participant.IsBlocked = blocked;
        await _context.SaveChangesAsync();

        return ToModel(participant, await CurrentAnswersAsync(sessionId));
    }

    // ---------- Helpers ----------

    /// <summary>Kahoot-style: a correct answer earns 500–1000 points, more the faster it comes.</summary>
    public static int ScoreFor(TimeSpan elapsed, TimeSpan limit)
    {
        var ratio = Math.Clamp(elapsed.TotalMilliseconds / limit.TotalMilliseconds, 0, 1);
        return (int)Math.Round(1000 * (1 - ratio / 2));
    }

    private async Task<QuizSession> LoadHostedSessionAsync(Guid sessionId, Guid teacherId)
    {
        await EnsureHostAsync(sessionId, teacherId);

        return await _context.QuizSessions.FirstOrDefaultAsync(session => session.Id == sessionId)
            ?? throw new QuizSessionNotFoundException(sessionId);
    }

    private async Task<QuizQuestion?> CurrentQuestionAsync(QuizSession session)
    {
        if (session.CurrentQuestionIndex < 0)
            return null;

        return await _context.QuizQuestions.AsNoTracking()
            .Where(question => question.QuizId == session.QuizId)
            .OrderBy(question => question.Order)
            .Skip(session.CurrentQuestionIndex)
            .FirstOrDefaultAsync();
    }

    /// <summary>Answers to the session's current question, keyed by participant.</summary>
    private async Task<Dictionary<Guid, QuizAnswer>> CurrentAnswersAsync(Guid sessionId)
    {
        var session = await _context.QuizSessions.AsNoTracking().FirstAsync(session => session.Id == sessionId);
        var question = await CurrentQuestionAsync(session);
        if (question is null)
            return [];

        return await _context.QuizAnswers.AsNoTracking()
            .Where(answer => answer.QuestionId == question.Id && answer.Participant.SessionId == sessionId)
            .ToDictionaryAsync(answer => answer.ParticipantId);
    }

    private async Task<(QuizSessionStateModel State, List<QuizParticipant> Participants, Dictionary<Guid, QuizAnswer> Answers)> LoadStateAsync(Guid sessionId)
    {
        var session = await _context.QuizSessions.AsNoTracking()
            .Include(session => session.Quiz)
            .FirstOrDefaultAsync(session => session.Id == sessionId)
            ?? throw new QuizSessionNotFoundException(sessionId);

        var questionCount = await _context.QuizQuestions.CountAsync(question => question.QuizId == session.QuizId);
        var question = await CurrentQuestionAsync(session);

        var participants = await _context.QuizParticipants.AsNoTracking()
            .Include(participant => participant.Student)
            .Where(participant => participant.SessionId == sessionId)
            .ToListAsync();

        var answers = question is null
            ? []
            : await _context.QuizAnswers.AsNoTracking()
                .Where(answer => answer.QuestionId == question.Id && answer.Participant.SessionId == sessionId)
                .ToDictionaryAsync(answer => answer.ParticipantId);

        var showQuestion = session.Status is QuizSessionStatus.Question or QuizSessionStatus.Reveal && question is not null;
        var revealed = session.Status == QuizSessionStatus.Reveal;
        var active = participants.Where(participant => !participant.IsBlocked).ToList();

        var state = new QuizSessionStateModel
        {
            SessionId = session.Id,
            QuizId = session.QuizId,
            QuizTitle = session.Quiz.Title,
            Topic = session.Quiz.Topic,
            Status = session.Status.ToString(),
            QuestionIndex = session.CurrentQuestionIndex,
            QuestionCount = questionCount,
            ExitLimit = ExitLimit,
            ServerTime = DateTime.UtcNow,
            PlayerCount = active.Count,
            AnsweredCount = active.Count(participant => answers.ContainsKey(participant.Id)),
            Question = showQuestion ? new QuizLiveQuestionModel
            {
                Id = question!.Id,
                Text = question.Text,
                Options = [.. question.Options],
                TimeLimitSeconds = question.TimeLimitSeconds,
                StartedAt = session.QuestionStartedAt ?? DateTime.UtcNow,
                EndsAt = (session.QuestionStartedAt ?? DateTime.UtcNow).AddSeconds(question.TimeLimitSeconds),
                CorrectOptionIndex = revealed ? question.CorrectOptionIndex : null,
                OptionCounts = revealed
                    ? Enumerable.Range(0, question.Options.Count)
                        .Select(index => answers.Values.Count(answer => answer.OptionIndex == index))
                        .ToArray()
                    : null,
            } : null,
            Leaderboard = Rank(active, answers, revealed || session.Status == QuizSessionStatus.Finished),
        };

        return (state, participants, answers);
    }

    private static QuizLeaderboardEntryModel[] Rank(List<QuizParticipant> participants, Dictionary<Guid, QuizAnswer> answers, bool withLastPoints)
    {
        var ordered = participants
            .OrderByDescending(participant => participant.Score)
            .ThenBy(participant => participant.JoinedAt)
            .ToList();

        var entries = new QuizLeaderboardEntryModel[ordered.Count];
        for (var i = 0; i < ordered.Count; i++)
        {
            var participant = ordered[i];
            var rank = i > 0 && ordered[i - 1].Score == participant.Score ? entries[i - 1].Rank : i + 1;
            entries[i] = new QuizLeaderboardEntryModel
            {
                ParticipantId = participant.Id,
                Name = FullName(participant.Student),
                Score = participant.Score,
                LastPoints = withLastPoints && answers.TryGetValue(participant.Id, out var answer) ? answer.Points : 0,
                Rank = rank,
            };
        }
        return entries;
    }

    private static QuizParticipantModel ToModel(QuizParticipant participant, Dictionary<Guid, QuizAnswer> answers, bool includeAnswer = false)
    {
        var hasAnswer = answers.TryGetValue(participant.Id, out var answer);
        return new QuizParticipantModel
        {
            Id = participant.Id,
            StudentId = participant.StudentId,
            Name = FullName(participant.Student),
            Score = participant.Score,
            Violations = participant.Violations,
            IsBlocked = participant.IsBlocked,
            HasAnswered = hasAnswer,
            AnswerIndex = includeAnswer && hasAnswer ? answer!.OptionIndex : null,
            JoinedAt = participant.JoinedAt,
        };
    }

    private static string FullName(Student student) => $"{student.Name} {student.Surname}".Trim();

    private async Task EnsureTeachesGroupAsync(Guid groupId, Guid teacherId)
    {
        var teaches = await _context.Groups.AnyAsync(
            group => group.Id == groupId && !group.IsDeleted && group.Teachers.Any(teacher => teacher.Id == teacherId));
        if (!teaches)
            throw new ForbiddenException();
    }

    private static void AddQuestions(Quiz quiz, SaveQuizRequest request)
    {
        var order = 0;
        foreach (var item in request.Questions!)
        {
            quiz.Questions.Add(new QuizQuestion
            {
                Order = order++,
                Text = item.Text!.Trim(),
                Options = item.Options!.Select(option => option.Trim()).ToList(),
                CorrectOptionIndex = item.CorrectOptionIndex,
                TimeLimitSeconds = item.TimeLimitSeconds,
            });
        }
    }
}
