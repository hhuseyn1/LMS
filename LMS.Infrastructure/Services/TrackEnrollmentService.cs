using LMS.Application.Constants;
using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LMS.Infrastructure.Services;

public class TrackEnrollmentService(
    ApplicationDbContext context,
    IStudentService studentService,
    ILogger<TrackEnrollmentService> logger) : ITrackEnrollmentService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IStudentService _studentService = studentService;
    private readonly ILogger<TrackEnrollmentService> _logger = logger;

    public async Task EnrollAsync(Guid studentId, Guid trackId)
    {
        // Projection over the status fields. The !IsDeleted global query filter applies, so a
        // soft-deleted (or nonexistent) student yields null -> 404.
        var student = await _context.Students
            .Where(dbStudent => dbStudent.Id == studentId)
            .Select(dbStudent => new
            {
                dbStudent.GraduatedAt,
                dbStudent.IsFrozen,
                dbStudent.IsOnAcademicLeave,
                dbStudent.Disabled
            })
            .FirstOrDefaultAsync()
            ?? throw new StudentNotFoundException(studentId);

        if (student.GraduatedAt is not null)
            throw new ParameterValidationException("studentId", "Cannot enroll a graduated student.");
        if (student.IsFrozen)
            throw new ParameterValidationException("studentId", "Cannot enroll a frozen student.");
        if (student.IsOnAcademicLeave)
            throw new ParameterValidationException("studentId", "Cannot enroll a student on academic leave.");
        if (student.Disabled is not null)
            throw new ParameterValidationException("studentId", "Cannot enroll a disabled student.");

        var track = await _context.Tracks
            .AsNoTracking()
            .FirstOrDefaultAsync(dbTrack => dbTrack.Id == trackId)
            ?? throw new TrackNotFoundException(trackId);

        if (!track.IsActive)
            throw new ParameterValidationException("trackId", "Cannot enroll a student in an inactive track.");

        var alreadyEnrolled = await _context.StudentTrackEnrollments
            .AnyAsync(enrollment => enrollment.StudentId == studentId && enrollment.TrackId == trackId);
        if (alreadyEnrolled)
            throw new TrackEnrollmentAlreadyExistsException(studentId, trackId);

        _context.StudentTrackEnrollments.Add(new StudentTrackEnrollment
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            TrackId = trackId,
            EnrolledAt = DateTime.UtcNow,
            Created = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        // A student may already satisfy every course at enroll time (e.g. re-enrolled after
        // completing the courses elsewhere) — reconcile completion immediately. Isolated: the
        // enrollment is already committed above and must never fail because of a completion
        // evaluation error.
        try
        {
            await EvaluateTrackCompletionAsync(studentId, trackId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Enrolled student {StudentId} in track {TrackId}, but completion evaluation failed.",
                studentId, trackId);
        }
    }

    public async Task UnenrollAsync(Guid studentId, Guid trackId)
    {
        var enrollment = await _context.StudentTrackEnrollments
            .FirstOrDefaultAsync(dbEnrollment => dbEnrollment.StudentId == studentId && dbEnrollment.TrackId == trackId)
            ?? throw new TrackEnrollmentNotFoundException(studentId, trackId);

        _context.StudentTrackEnrollments.Remove(enrollment);
        await _context.SaveChangesAsync();
    }

    public async Task<StudentTrackEnrollmentModel[]> GetStudentTracksAsync(Guid studentId)
    {
        // Unknown or soft-deleted student -> 404 (default query filter applies) rather than an
        // empty list. The self endpoint passes a JWT-derived id, so the student always exists.
        if (!await _context.Students.AnyAsync(student => student.Id == studentId))
            throw new StudentNotFoundException(studentId);

        // Query 1: the student's enrollments with their track names.
        var enrollments = await _context.StudentTrackEnrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.StudentId == studentId)
            .OrderBy(enrollment => enrollment.EnrolledAt)
            .Select(enrollment => new
            {
                enrollment.Id,
                enrollment.TrackId,
                TrackName = enrollment.Track.Name,
                enrollment.EnrolledAt,
                enrollment.CompletedAt
            })
            .ToListAsync();

        if (enrollments.Count == 0)
            return [];

        var trackIds = enrollments.Select(enrollment => enrollment.TrackId).Distinct().ToList();

        // Query 2: the ordered course sequence for every track involved.
        var trackCourses = await _context.TrackCourses
            .AsNoTracking()
            .Where(trackCourse => trackIds.Contains(trackCourse.TrackId))
            .Select(trackCourse => new
            {
                trackCourse.TrackId,
                trackCourse.CourseId,
                CourseName = trackCourse.Course.Name,
                trackCourse.Order
            })
            .ToListAsync();

        var courseIds = trackCourses.Select(trackCourse => trackCourse.CourseId).Distinct().ToList();

        // Query 3: the student's submissions rolled up to a course via Exam.Group.CourseId.
        var submissionsByCourse = await LoadSubmissionsByCourseAsync(studentId, courseIds, CancellationToken.None);
        var coursesByTrack = trackCourses.ToLookup(trackCourse => trackCourse.TrackId);

        var models = new List<StudentTrackEnrollmentModel>(enrollments.Count);
        foreach (var enrollment in enrollments)
        {
            var orderedCourses = coursesByTrack[enrollment.TrackId]
                .Select(trackCourse => (trackCourse.CourseId, trackCourse.CourseName, trackCourse.Order));

            var progress = BuildCourseProgress(orderedCourses, submissionsByCourse);

            models.Add(new StudentTrackEnrollmentModel
            {
                EnrollmentId = enrollment.Id,
                TrackId = enrollment.TrackId,
                TrackName = enrollment.TrackName,
                EnrolledAt = BakuTimeConverter.ToBaku(enrollment.EnrolledAt),
                CompletedAt = enrollment.CompletedAt.HasValue
                    ? BakuTimeConverter.ToBaku(enrollment.CompletedAt.Value)
                    : null,
                AllCoursesCompleted = IsFullyCompleted(progress),
                Courses = progress
            });
        }

        return models.ToArray();
    }

    public async Task EvaluateTrackCompletionAsync(Guid studentId, Guid trackId, CancellationToken cancellationToken = default)
    {
        var enrollment = await _context.StudentTrackEnrollments
            .FirstOrDefaultAsync(
                dbEnrollment => dbEnrollment.StudentId == studentId && dbEnrollment.TrackId == trackId,
                cancellationToken);

        if (enrollment is null || enrollment.CompletedAt is not null)
            return;

        if (!await IsTrackFullyCompletedAsync(studentId, trackId, cancellationToken))
            return;

        // CompletedAt is an immutable audit stamp: it records WHEN the enrollment first reached
        // full completion and is intentionally never cleared. A later regrade-below-pass or
        // submission reset lowers the live-derived AllCoursesCompleted, but does not revoke the
        // recorded completion (mirroring one-way graduation). See StudentTrackEnrollmentModel.
        enrollment.CompletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        // Track completion aligns with student-wide graduation by reusing the existing guards.
        // If a guard blocks (unpaid installments, academic leave, frozen, already graduated),
        // the track stays completed and graduation simply remains pending — never throw here.
        try
        {
            await _studentService.RecordGraduationAsync(studentId);

            // Graduation was newly recorded by this call — capture the permanent certificate for
            // the track that triggered it. Isolated so a snapshot failure never breaks completion.
            await CreateGraduationSnapshotAsync(studentId, trackId, cancellationToken);
        }
        catch (GraduationAlreadyRecordedException)
        {
            // Student already graduated — snapshot already exists from the first completion.
        }
        catch (ParameterValidationException ex)
        {
            _logger.LogInformation(
                "Track {TrackId} completed for student {StudentId}; graduation pending: {Reason}",
                trackId, studentId, ex.Message);
        }
    }

    public async Task CreateGraduationSnapshotAsync(Guid studentId, Guid? trackId = null, CancellationToken cancellationToken = default)
    {
        // Idempotent: one snapshot per student. Also guards the concurrent second-track race.
        if (await _context.GraduationSnapshots.AnyAsync(snapshot => snapshot.StudentId == studentId, cancellationToken))
            return;

        // Only snapshot students who are actually graduated. GraduatedAt is stored UTC and carried
        // onto the snapshot as-is (converted to Baku on read, like the rest of the subsystem).
        var graduatedAt = await _context.Students
            .Where(student => student.Id == studentId)
            .Select(student => student.GraduatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (graduatedAt is null)
            return;

        // Manual graduation supplies no track — certify the completed enrollment (earliest one).
        var certifyingTrackId = trackId ?? await _context.StudentTrackEnrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.StudentId == studentId && enrollment.CompletedAt != null)
            .OrderBy(enrollment => enrollment.CompletedAt)
            .Select(enrollment => (Guid?)enrollment.TrackId)
            .FirstOrDefaultAsync(cancellationToken);
        if (certifyingTrackId is null)
            return;

        var completedCourses = await DeriveCompletedCoursesAsync(studentId, certifyingTrackId.Value, cancellationToken);

        var snapshot = new GraduationSnapshot
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            TrackId = certifyingTrackId.Value,
            GraduatedAt = graduatedAt.Value,
            Created = DateTime.UtcNow,
            Courses = completedCourses
                .Select(course => new GraduationSnapshotCourse
                {
                    Id = Guid.NewGuid(),
                    CourseId = course.CourseId,
                    CourseName = course.CourseName,
                    Grade = course.Grade,
                    GradedAt = course.GradedAt,
                    Created = DateTime.UtcNow
                })
                .ToList()
        };

        _context.GraduationSnapshots.Add(snapshot);
        await _context.SaveChangesAsync(cancellationToken);
    }

    // Reuses the same submission derivation and latest-graded / pass-mark rules as
    // BuildCourseProgress, returning only the Completed courses with the grade and graded date
    // of the submission that completed them.
    private async Task<List<(Guid CourseId, string CourseName, int Grade, DateTime GradedAt)>> DeriveCompletedCoursesAsync(
        Guid studentId, Guid trackId, CancellationToken cancellationToken)
    {
        var courses = await _context.TrackCourses
            .AsNoTracking()
            .Where(trackCourse => trackCourse.TrackId == trackId)
            .Select(trackCourse => new
            {
                trackCourse.CourseId,
                CourseName = trackCourse.Course.Name,
                trackCourse.Order
            })
            .ToListAsync(cancellationToken);

        var result = new List<(Guid, string, int, DateTime)>();
        if (courses.Count == 0)
            return result;

        var courseIds = courses.Select(course => course.CourseId).ToList();
        var submissionsByCourse = await LoadSubmissionsByCourseAsync(studentId, courseIds, cancellationToken);

        foreach (var course in courses.OrderBy(course => course.Order))
        {
            var latestGraded = submissionsByCourse[course.CourseId]
                .Where(submission => submission.Grade.HasValue)
                .OrderByDescending(submission => submission.GradedAt)
                .ThenByDescending(submission => submission.SubmittedAt)
                .FirstOrDefault();

            if (latestGraded is not null && latestGraded.Grade >= AppConstants.PassMark)
            {
                result.Add((
                    course.CourseId,
                    course.CourseName,
                    latestGraded.Grade!.Value,
                    latestGraded.GradedAt ?? latestGraded.SubmittedAt));
            }
        }

        return result;
    }

    public async Task EvaluateGroupCompletionAsync(Guid studentId, Guid groupId, CancellationToken cancellationToken = default)
    {
        var courseId = await _context.Groups
            .AsNoTracking()
            .Where(group => group.Id == groupId)
            .Select(group => group.CourseId)
            .FirstOrDefaultAsync(cancellationToken);

        if (courseId is null)
            return;

        var trackIds = await _context.StudentTrackEnrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.StudentId == studentId
                && enrollment.CompletedAt == null
                && enrollment.Track.Courses.Any(trackCourse => trackCourse.CourseId == courseId.Value))
            .Select(enrollment => enrollment.TrackId)
            .ToListAsync(cancellationToken);

        foreach (var trackId in trackIds)
        {
            // Isolate each track: a failure evaluating one enrollment must not skip the others.
            try
            {
                await EvaluateTrackCompletionAsync(studentId, trackId, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to evaluate completion for student {StudentId} track {TrackId} after grading.",
                    studentId, trackId);
            }
        }
    }

    private async Task<bool> IsTrackFullyCompletedAsync(Guid studentId, Guid trackId, CancellationToken cancellationToken)
    {
        var courses = await _context.TrackCourses
            .AsNoTracking()
            .Where(trackCourse => trackCourse.TrackId == trackId)
            .Select(trackCourse => new
            {
                trackCourse.CourseId,
                CourseName = trackCourse.Course.Name,
                trackCourse.Order
            })
            .ToListAsync(cancellationToken);

        if (courses.Count == 0)
            return false;

        var courseIds = courses.Select(course => course.CourseId).ToList();
        var submissionsByCourse = await LoadSubmissionsByCourseAsync(studentId, courseIds, cancellationToken);

        var progress = BuildCourseProgress(
            courses.Select(course => (course.CourseId, course.CourseName, course.Order)),
            submissionsByCourse);

        return IsFullyCompleted(progress);
    }

    private async Task<ILookup<Guid, SubmissionRow>> LoadSubmissionsByCourseAsync(
        Guid studentId, List<Guid> courseIds, CancellationToken cancellationToken)
    {
        if (courseIds.Count == 0)
            return Enumerable.Empty<SubmissionRow>().ToLookup(row => row.CourseId);

        var rows = await _context.ExamSubmissions
            .AsNoTracking()
            // Ignore query filters so a course's completion is preserved even after its cohort
            // Group is soft-deleted: the Exam.Group join otherwise inherits Group's !IsDeleted
            // filter and would silently drop the student's graded submissions, reverting a
            // Completed course to NotStarted. Submission history is keyed on StudentId, which
            // is filtered explicitly below.
            .IgnoreQueryFilters()
            .Where(submission => submission.StudentId == studentId
                && submission.Exam!.Group!.CourseId != null
                && courseIds.Contains(submission.Exam.Group.CourseId!.Value))
            .Select(submission => new
            {
                CourseId = submission.Exam!.Group!.CourseId!.Value,
                submission.Grade,
                submission.GradedAt,
                submission.SubmittedAt
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new SubmissionRow(row.CourseId, row.Grade, row.GradedAt, row.SubmittedAt))
            .ToLookup(row => row.CourseId);
    }

    private static TrackCourseProgressModel[] BuildCourseProgress(
        IEnumerable<(Guid CourseId, string CourseName, int Order)> orderedCourses,
        ILookup<Guid, SubmissionRow> submissionsByCourse)
    {
        var result = new List<TrackCourseProgressModel>();
        var allPrecedingCompleted = true;

        foreach (var course in orderedCourses.OrderBy(course => course.Order))
        {
            var submissions = submissionsByCourse[course.CourseId];

            // "Latest graded" = the most recently graded submission (GradedAt desc), with the
            // most recent submission breaking ties.
            var latestGraded = submissions
                .Where(submission => submission.Grade.HasValue)
                .OrderByDescending(submission => submission.GradedAt)
                .ThenByDescending(submission => submission.SubmittedAt)
                .FirstOrDefault();

            CourseProgressStatus status;
            int? latestGrade = null;

            if (latestGraded is not null)
            {
                latestGrade = latestGraded.Grade;
                status = latestGraded.Grade >= AppConstants.PassMark
                    ? CourseProgressStatus.Completed
                    : CourseProgressStatus.Failed;
            }
            else if (submissions.Any())
            {
                status = CourseProgressStatus.InProgress;
            }
            else
            {
                status = CourseProgressStatus.NotStarted;
            }

            result.Add(new TrackCourseProgressModel
            {
                CourseId = course.CourseId,
                CourseName = course.CourseName,
                Order = course.Order,
                Status = status,
                LatestGrade = latestGrade,
                IsUnlocked = allPrecedingCompleted
            });

            // A course unlocks only when all preceding courses in the sequence are completed.
            allPrecedingCompleted = allPrecedingCompleted && status == CourseProgressStatus.Completed;
        }

        return result.ToArray();
    }

    private static bool IsFullyCompleted(TrackCourseProgressModel[] progress) =>
        progress.Length > 0 && progress.All(course => course.Status == CourseProgressStatus.Completed);

    private sealed class SubmissionRow(Guid courseId, int? grade, DateTime? gradedAt, DateTime submittedAt)
    {
        public Guid CourseId { get; } = courseId;
        public int? Grade { get; } = grade;
        public DateTime? GradedAt { get; } = gradedAt;
        public DateTime SubmittedAt { get; } = submittedAt;
    }
}
