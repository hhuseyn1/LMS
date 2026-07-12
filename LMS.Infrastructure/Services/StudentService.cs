using LMS.Application.Constants;
using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LMS.Infrastructure.Services;

public class StudentService(
    ApplicationDbContext context,
    IPasswordService passwordService,
    ILogger<StudentService> logger) : IStudentService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IPasswordService _passwordService = passwordService;
    private readonly ILogger<StudentService> _logger = logger;

    private static readonly Action<ILogger, Guid, Guid, int, string, Exception?> LogPendingPaymentsCancelled =
        LoggerMessage.Define<Guid, Guid, int, string>(
            LogLevel.Warning,
            new EventId(2000, nameof(LogPendingPaymentsCancelled)),
            "Pending payments cancelled on student delete. StudentId={StudentId}, CallerId={CallerId}, CancelledCount={CancelledCount}, Reason={Reason}");

    public async Task<Page<StudentModel>> GetStudentsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false, Guid? facultyId = null)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<StudentModel>();

        var query = _context.Students
            .Include(student => student.Group)
            .AsNoTracking()
            .ApplyILikeFilter(filterBy, filterValue);

        if (facultyId.HasValue)
            query = query.Where(s => s.Group != null && s.Group.FacultyId == facultyId.Value);

        var count = await query.CountAsync();

        var items = await query
            .ApplyOrderBy(orderBy, isDescending)
            .Skip(skip)
            .Take(take)
            .Select(student => student.MapToModel())
            .ToArrayAsync();

        return new Page<StudentModel>
        {
            Count = count,
            Items = items
        };
    }

    public async Task<StudentModel> GetStudentByIdAsync(Guid studentId, Guid callerId, Roles callerRole)
    {
        var student = await _context.Students
            .Include(student => student.Group)
                .ThenInclude(g => g!.Faculty)
            .AsNoTracking()
            .FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (callerRole == Roles.Teacher)
        {
            var inGroup = student.GroupId.HasValue && await _context.Groups
                .AnyAsync(g => g.Id == student.GroupId.Value && g.Teachers.Any(t => t.Id == callerId));
            if (!inGroup)
                throw new ForbiddenException();
        }

        return student.MapToModel();
    }

    public async Task<StudentModel[]> GetMyStudentsAsync(Guid teacherUserId)
    {
        var teacherExists = await _context.Teachers
            .AsNoTracking()
            .AnyAsync(teacher => teacher.Id == teacherUserId);

        if (!teacherExists)
            throw new TeacherNotFoundException(teacherUserId);

        var groupIds = await _context.Groups
            .AsNoTracking()
            .Where(group => group.Teachers.Any(teacher => teacher.Id == teacherUserId))
            .Select(group => group.Id)
            .ToListAsync();

        return await _context.Students
            .AsNoTracking()
            .Include(student => student.Group)
            .Where(student => student.GroupId != null && groupIds.Contains(student.GroupId.Value))
            .OrderBy(student => student.Surname)
            .ThenBy(student => student.Name)
            .Select(student => student.MapToModel())
            .ToArrayAsync();
    }

    public async Task CreateStudentAsync(CreateStudentRequest request, Guid createdById)
    {
        var group = await _context.Groups
            .Include(g => g.Faculty)
            .FirstOrDefaultAsync(g => g.Id == request.GroupId)
            ?? await ResolveTargetGroupForNewStudentAsync(request.GroupId);

        if (group.Faculty?.BasePrice == null)
            throw new ParameterValidationException("GroupId",
                "The faculty for this group does not have a base price configured. Please set it in Faculty settings.");

        // Bypass the soft-delete query filter so a soft-deleted student's email is also
        // considered: an active match is a hard conflict, a deleted match should be
        // reactivated rather than re-inserted (which would violate the unique email index).
        var existing = await _context.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(user => user.Email == request.Email)
            .Select(user => new { user.IsDeleted, user.Role })
            .FirstOrDefaultAsync();

        if (existing is not null)
        {
            if (existing is { IsDeleted: true, Role: Roles.Student })
                throw new StudentDeletedException(
                    $"A deleted student already uses the email '{request.Email}'. Reactivate that student instead of creating a new one.");

            throw new StudentAlreadyExistsException(request.Email!);
        }

        var plan = await _context.PaymentPlanTypes
            .FirstOrDefaultAsync(p => p.Id == request.PaymentPlanTypeId && p.IsActive)
            ?? throw new PaymentPlanTypeNotFoundException(request.PaymentPlanTypeId);

        var hashedPassword = _passwordService.HashPassword(request.Password!);
        var newStudent = new Student(request.Name!, request.Surname!, request.Email!, hashedPassword)
        {
            Id = Guid.NewGuid(),
            GroupId = group.Id,
            Group = group,
            GroupEnrolledAt = DateOnly.FromDateTime(DateTime.UtcNow),
            Patronymic = string.IsNullOrWhiteSpace(request.Patronymic) ? null : request.Patronymic.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim()
        };

        var basePrice = group.Faculty.BasePrice.Value;
        var discountedTotal = basePrice * (1m - plan.DiscountPercentage / 100m);
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var count = (int)Math.Ceiling((double)plan.TotalDurationMonths / plan.IntervalMonths);
        var installmentAmount = Math.Round(discountedTotal / count, 2);

        var installments = Enumerable.Range(0, count)
            .Select(i => new PaymentInstallment
            {
                Id = Guid.NewGuid(),
                DueDate = startDate.AddMonths(i * plan.IntervalMonths),
                Amount = installmentAmount,
                Label = BuildInstallmentLabel(i + 1, count, plan.IntervalMonths),
                Created = DateTime.UtcNow
            })
            .ToList();

        var schedule = new PaymentSchedule
        {
            Id = Guid.NewGuid(),
            StudentId = newStudent.Id,
            Description = plan.Name,
            CreatedById = createdById,
            Created = DateTime.UtcNow,
            PaymentPlanTypeId = plan.Id,
            BaseCoursePrice = basePrice,
            Installments = installments
        };

        _context.Students.Add(newStudent);
        _context.PaymentSchedules.Add(schedule);

        // Open the student's first StudentGroupHistory record for the group they enrol into.
        _context.StudentGroupHistories.Add(new StudentGroupHistory
        {
            Id = Guid.NewGuid(),
            StudentId = newStudent.Id,
            GroupId = group.Id,
            JoinedAt = BakuTimeConverter.Now,
            Created = BakuTimeConverter.Now
        });

        await _context.SaveChangesAsync();
    }

    private static string BuildInstallmentLabel(int num, int total, int intervalMonths)
    {
        if (total == 1) return "Full payment";
        var unit = intervalMonths switch
        {
            1 => "Month",
            3 => "Quarter",
            6 => "Half-year",
            12 => "Year",
            _ => $"{intervalMonths}-month period"
        };
        return $"{unit} {num} of {total}";
    }

    public async Task UpdateStudentAsync(Guid studentId, UpdateStudentRequest request, Guid callerId, Roles callerRole)
    {
        if (callerRole == Roles.Student && studentId != callerId)
            throw new ForbiddenException();

        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (!string.IsNullOrWhiteSpace(request.Name))
            student.Name = request.Name;

        if (!string.IsNullOrWhiteSpace(request.Surname))
            student.Surname = request.Surname;

        if (!string.IsNullOrWhiteSpace(request.Patronymic))
            student.Patronymic = request.Patronymic;

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
            student.PhoneNumber = request.PhoneNumber;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteStudentAsync(Guid studentId, Guid callerId, bool cancelPendingPayments = false, string? cancelReason = null)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var pendingInstallments = await _context.PaymentInstallments
            .Where(i => i.PaymentSchedule.StudentId == studentId && i.PaidAt == null && i.CancelledAt == null)
            .ToListAsync();

        if (pendingInstallments.Count > 0)
        {
            // Block by default. An Admin/Manager may override by explicitly confirming and
            // supplying a reason, which cancels the outstanding installments (audited) first.
            if (!cancelPendingPayments)
                throw new PendingPaymentsException(
                    $"This student has {pendingInstallments.Count} pending (unpaid) installment(s). " +
                    "Confirm cancellation of the pending payments with a reason to proceed.");

            if (string.IsNullOrWhiteSpace(cancelReason))
                throw new ParameterValidationException("cancelReason",
                    "A reason is required to cancel pending payments when deleting a student.");

            var now = DateTime.UtcNow;
            foreach (var installment in pendingInstallments)
            {
                installment.CancelledAt = now;
                installment.CancelledById = callerId;
                installment.CancelReason = cancelReason.Trim();
            }

            LogPendingPaymentsCancelled(_logger, studentId, callerId, pendingInstallments.Count, cancelReason.Trim(), null);
        }

        student.IsDeleted = true;
        student.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    public async Task ReactivateStudentAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ParameterValidationException("email", "Email is required to reactivate a student.");

        var student = await _context.Students
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(student => student.Email == email && student.IsDeleted)
            ?? throw new StudentNotFoundException(Guid.Empty);

        student.IsDeleted = false;
        student.DeletedAt = null;
        await _context.SaveChangesAsync();
    }

    public async Task AssignStudentToGroupAsync(Guid studentId, Guid groupId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        student.GroupId = groupId;
        student.GroupEnrolledAt = DateOnly.FromDateTime(DateTime.UtcNow);
        await RecordGroupChangeAsync(studentId, groupId);
        await _context.SaveChangesAsync();
    }

    public async Task RemoveStudentFromGroupAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var defaultGroup = await EnsureDefaultGroupWithCapacityAsync();
        student.GroupId = defaultGroup.Id;
        student.GroupEnrolledAt = DateOnly.FromDateTime(DateTime.UtcNow);
        await RecordGroupChangeAsync(studentId, defaultGroup.Id);
        await _context.SaveChangesAsync();
    }

    // Maintains the StudentGroupHistory audit log alongside any change to Student.GroupId:
    // closes the student's currently-open membership (if any) and, when moving to a real group,
    // opens a new one. Passing a null newGroupId only closes the open record (no new insert).
    // The caller must invoke SaveChangesAsync to persist both this and the Student.GroupId change.
    private async Task RecordGroupChangeAsync(Guid studentId, Guid? newGroupId)
    {
        var now = BakuTimeConverter.Now;

        var openRecord = await _context.StudentGroupHistories
            .FirstOrDefaultAsync(history => history.StudentId == studentId && history.LeftAt == null);

        if (openRecord is not null)
        {
            // Already sitting in the target group with an open record — nothing to change.
            if (openRecord.GroupId == newGroupId)
                return;

            openRecord.LeftAt = now;
        }

        if (newGroupId is not null)
        {
            _context.StudentGroupHistories.Add(new StudentGroupHistory
            {
                Id = Guid.NewGuid(),
                StudentId = studentId,
                GroupId = newGroupId,
                JoinedAt = now,
                Created = now
            });
        }
    }

    public async Task<Guid> GetDefaultGroupIdForNewEnrollmentAsync()
    {
        var group = await EnsureDefaultGroupWithCapacityAsync();
        return group.Id;
    }

    public async Task RecordGraduationAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(dbStudent => dbStudent.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (student.GraduatedAt.HasValue)
            throw new GraduationAlreadyRecordedException();

        var hasUnpaid = await _context.PaymentInstallments
            .AnyAsync(i => i.PaymentSchedule.StudentId == studentId && i.PaidAt == null && i.CancelledAt == null);
        if (hasUnpaid)
            throw new ParameterValidationException("studentId", "Cannot graduate a student with unpaid installments.");

        if (student.IsOnAcademicLeave)
            throw new ParameterValidationException("studentId", "Cannot graduate a student currently on academic leave.");

        if (student.IsFrozen)
            throw new ParameterValidationException("studentId", "Cannot graduate a frozen student.");

        student.GraduatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    public async Task<GroupHistoryItemModel[]> GetGroupHistoryAsync(Guid studentId)
    {
        var studentExists = await _context.Students.AnyAsync(student => student.Id == studentId);
        if (!studentExists)
            throw new StudentNotFoundException(studentId);

        // IgnoreQueryFilters so the name of a soft-deleted group still resolves in the timeline.
        return await _context.StudentGroupHistories
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(history => history.StudentId == studentId)
            .OrderByDescending(history => history.JoinedAt)
            .Select(history => new GroupHistoryItemModel
            {
                GroupId = history.GroupId,
                GroupName = history.Group != null ? history.Group.Name : null,
                JoinedAt = history.JoinedAt,
                LeftAt = history.LeftAt
            })
            .ToArrayAsync();
    }

    public async Task<GraduationSnapshotModel> GetGraduationSnapshotAsync(Guid studentId)
    {
        // The track name is joined for display only; timestamps are stored UTC and converted to
        // Baku on read, matching the rest of the graduation subsystem (EnrolledAt/CompletedAt).
        var snapshot = await _context.GraduationSnapshots
            .AsNoTracking()
            .Where(snapshot => snapshot.StudentId == studentId)
            .Select(snapshot => new GraduationSnapshotModel
            {
                StudentId = snapshot.StudentId,
                TrackId = snapshot.TrackId,
                TrackName = _context.Tracks
                    .Where(track => track.Id == snapshot.TrackId)
                    .Select(track => track.Name)
                    .FirstOrDefault(),
                GraduatedAt = BakuTimeConverter.ToBaku(snapshot.GraduatedAt),
                Courses = snapshot.Courses
                    .OrderBy(course => course.CourseName)
                    .Select(course => new GraduationSnapshotCourseModel
                    {
                        CourseId = course.CourseId,
                        CourseName = course.CourseName,
                        Grade = course.Grade,
                        GradedAt = BakuTimeConverter.ToBaku(course.GradedAt)
                    })
                    .ToArray()
            })
            .FirstOrDefaultAsync()
            ?? throw new GraduationSnapshotNotFoundException(studentId);

        return snapshot;
    }

    public async Task<StudentRankingModel[]> GetGroupRankingAsync(Guid groupId)
    {
        var studentIds = await _context.Students
            .AsNoTracking()
            .Where(s => s.GroupId == groupId && s.Disabled == null && s.GraduatedAt == null)
            .Select(s => new { s.Id, s.Name, s.Surname, s.Patronymic, s.PhotoUrl })
            .ToArrayAsync();

        var ranked = new List<(Guid Id, string Name, string Surname, string? Patronymic, string? Photo, int Total, double Avg)>();

        foreach (var s in studentIds)
        {
            var (total, avg) = await CalculateStudentPointsAsync(s.Id);
            ranked.Add((s.Id, s.Name, s.Surname, s.Patronymic, s.PhotoUrl, total, avg));
        }

        return ranked
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.Surname)
            .ThenBy(x => x.Name)
            .ThenBy(x => x.Patronymic)
            .Select((x, i) => new StudentRankingModel
            {
                StudentId = x.Id,
                FullName = $"{x.Name} {x.Surname}",
                Patronymic = x.Patronymic,
                PhotoUrl = x.Photo,
                TotalPoints = x.Total,
                Rank = i + 1,
                GradeCategory = GetGradeCategory(x.Avg)
            })
            .ToArray();
    }

    public async Task<StudentRankingModel[]> GetFacultyRankingAsync(Guid facultyId)
    {
        var studentIds = await _context.Students
            .AsNoTracking()
            .Where(s => s.Group != null && s.Group.FacultyId == facultyId && s.Disabled == null && s.GraduatedAt == null)
            .Select(s => new { s.Id, s.Name, s.Surname, s.Patronymic, s.PhotoUrl })
            .ToArrayAsync();

        var ranked = new List<(Guid Id, string Name, string Surname, string? Patronymic, string? Photo, int Total, double Avg)>();

        foreach (var s in studentIds)
        {
            var (total, avg) = await CalculateStudentPointsAsync(s.Id);
            ranked.Add((s.Id, s.Name, s.Surname, s.Patronymic, s.PhotoUrl, total, avg));
        }

        return ranked
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.Surname)
            .ThenBy(x => x.Name)
            .ThenBy(x => x.Patronymic)
            .Select((x, i) => new StudentRankingModel
            {
                StudentId = x.Id,
                FullName = $"{x.Name} {x.Surname}",
                Patronymic = x.Patronymic,
                PhotoUrl = x.Photo,
                TotalPoints = x.Total,
                Rank = i + 1,
                GradeCategory = GetGradeCategory(x.Avg)
            })
            .ToArray();
    }

    public async Task<StudentRankingModel[]> GetMyGroupRankingAsync(Guid studentId)
    {
        var student = await _context.Students
            .AsNoTracking()
            .Where(s => s.Id == studentId)
            .Select(s => new { s.GroupId })
            .FirstOrDefaultAsync();

        if (student?.GroupId == null)
            return [];

        return await GetGroupRankingAsync(student.GroupId.Value);
    }

    public async Task<StudentRankingModel[]> GetMyFacultyRankingAsync(Guid studentId)
    {
        var facultyId = await _context.Students
            .AsNoTracking()
            .Where(s => s.Id == studentId && s.GroupId != null)
            .Join(_context.Groups, s => s.GroupId, g => g.Id, (s, g) => g.FacultyId)
            .FirstOrDefaultAsync();

        if (facultyId == null)
            return [];

        return await GetFacultyRankingAsync(facultyId.Value);
    }

    public async Task<MyRankingModel> GetMyRankingAsync(Guid studentId)
    {
        var student = await _context.Students
            .AsNoTracking()
            .Include(s => s.Group)
                .ThenInclude(g => g!.Faculty)
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var (myTotal, myAvg) = await CalculateStudentPointsAsync(studentId);

        var result = new MyRankingModel
        {
            TotalPoints = myTotal,
            GradeCategory = GetGradeCategory(myAvg),
            GroupRank = 1,
            GroupSize = 1
        };

        if (student.GroupId.HasValue)
        {
            var groupRanking = await GetGroupRankingAsync(student.GroupId.Value);
            result.GroupSize = groupRanking.Length;
            var myEntry = groupRanking.FirstOrDefault(r => r.StudentId == studentId);
            result.GroupRank = myEntry?.Rank ?? 1;

            if (student.Group?.FacultyId.HasValue == true)
            {
                var facultyRanking = await GetFacultyRankingAsync(student.Group.FacultyId.Value);
                result.FacultySize = facultyRanking.Length;
                result.FacultyName = student.Group.Faculty?.Name;
                var myFacultyEntry = facultyRanking.FirstOrDefault(r => r.StudentId == studentId);
                result.FacultyRank = myFacultyEntry?.Rank;
            }
        }

        return result;
    }

    public async Task<StudentWatchlistItemModel[]> GetWatchlistAsync(Guid? groupId)
    {
        var studentsQuery = _context.Students
            .AsNoTracking()
            .Where(s => s.Disabled == null && s.GraduatedAt == null);

        if (groupId.HasValue)
            studentsQuery = studentsQuery.Where(s => s.GroupId == groupId.Value);

        var students = await studentsQuery
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Surname,
                s.Patronymic,
                s.GroupId,
                GroupName = s.Group != null ? s.Group.Name : null
            })
            .OrderBy(s => s.GroupName)
            .ThenBy(s => s.Surname)
            .ThenBy(s => s.Name)
            .ToArrayAsync();

        var result = new List<StudentWatchlistItemModel>(students.Length);
        var now = DateTime.UtcNow;

        foreach (var s in students)
        {
            var absenceCount = await _context.LessonAttendances
                .Where(la => la.StudentId == s.Id && la.Status == Domain.Enums.AttendanceStatus.Absent)
                .CountAsync();

            var totalLessons = await _context.LessonAttendances
                .Where(la => la.StudentId == s.Id)
                .CountAsync();

            int missingHomeworkCount = 0;
            if (s.GroupId.HasValue)
            {
                var groupHomeworkIds = await _context.Homeworks
                    .Where(hw => hw.GroupId == s.GroupId.Value && hw.Deadline < now)
                    .Select(hw => hw.Id)
                    .ToArrayAsync();

                var submittedHomeworkIds = await _context.HomeworkSubmissions
                    .Where(sub => sub.StudentId == s.Id && groupHomeworkIds.Contains(sub.HomeworkId))
                    .Select(sub => sub.HomeworkId)
                    .ToArrayAsync();

                missingHomeworkCount = groupHomeworkIds.Length - submittedHomeworkIds.Length;
                if (missingHomeworkCount < 0) missingHomeworkCount = 0;
            }

            var recentAttendances = await _context.LessonAttendances
                .Where(la => la.StudentId == s.Id)
                .Include(la => la.Lesson)
                .OrderByDescending(la => la.Lesson.Date)
                .ThenByDescending(la => la.Lesson.StartTime)
                .ToArrayAsync();

            int consecutiveAbsences = 0;
            foreach (var a in recentAttendances)
            {
                if (a.Status == Domain.Enums.AttendanceStatus.Absent) consecutiveAbsences++;
                else break;
            }

            var (total, avg) = await CalculateStudentPointsAsync(s.Id);

            result.Add(new StudentWatchlistItemModel
            {
                StudentId = s.Id,
                FullName = $"{s.Name} {s.Surname}",
                Patronymic = s.Patronymic,
                GroupId = s.GroupId,
                GroupName = s.GroupName,
                TotalPoints = total,
                GradeCategory = GetGradeCategory(avg),
                AbsenceCount = absenceCount,
                TotalLessons = totalLessons,
                MissingHomeworkCount = missingHomeworkCount,
                ConsecutiveAbsences = consecutiveAbsences,
                AverageGrade = avg
            });
        }

        return result.ToArray();
    }

    public async Task<StudentWatchlistItemModel[]> GetTeacherWatchlistAsync(Guid teacherId)
    {
        var groupIds = await _context.Groups
            .AsNoTracking()
            .Where(g => g.Teachers.Any(t => t.Id == teacherId))
            .Select(g => g.Id)
            .ToArrayAsync();

        if (groupIds.Length == 0)
            return [];

        var students = await _context.Students
            .AsNoTracking()
            .Where(s => s.Disabled == null && s.GraduatedAt == null && s.GroupId.HasValue && groupIds.Contains(s.GroupId!.Value))
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Surname,
                s.Patronymic,
                s.GroupId,
                GroupName = s.Group != null ? s.Group.Name : null
            })
            .OrderBy(s => s.GroupName)
            .ThenBy(s => s.Surname)
            .ThenBy(s => s.Name)
            .ToArrayAsync();

        var result = new List<StudentWatchlistItemModel>(students.Length);
        var now = DateTime.UtcNow;

        foreach (var s in students)
        {
            var absenceCount = await _context.LessonAttendances
                .Where(la => la.StudentId == s.Id && la.Status == Domain.Enums.AttendanceStatus.Absent)
                .CountAsync();

            var totalLessons = await _context.LessonAttendances
                .Where(la => la.StudentId == s.Id)
                .CountAsync();

            int missingHomeworkCount = 0;
            if (s.GroupId.HasValue)
            {
                var groupHomeworkIds = await _context.Homeworks
                    .Where(hw => hw.GroupId == s.GroupId.Value && hw.Deadline < now)
                    .Select(hw => hw.Id)
                    .ToArrayAsync();

                var submittedHomeworkIds = await _context.HomeworkSubmissions
                    .Where(sub => sub.StudentId == s.Id && groupHomeworkIds.Contains(sub.HomeworkId))
                    .Select(sub => sub.HomeworkId)
                    .ToArrayAsync();

                missingHomeworkCount = groupHomeworkIds.Length - submittedHomeworkIds.Length;
                if (missingHomeworkCount < 0) missingHomeworkCount = 0;
            }

            var recentAttendances2 = await _context.LessonAttendances
                .Where(la => la.StudentId == s.Id)
                .Include(la => la.Lesson)
                .OrderByDescending(la => la.Lesson.Date)
                .ThenByDescending(la => la.Lesson.StartTime)
                .ToArrayAsync();

            int consecutiveAbsences2 = 0;
            foreach (var a in recentAttendances2)
            {
                if (a.Status == Domain.Enums.AttendanceStatus.Absent) consecutiveAbsences2++;
                else break;
            }

            var (total, avg) = await CalculateStudentPointsAsync(s.Id);

            result.Add(new StudentWatchlistItemModel
            {
                StudentId = s.Id,
                FullName = $"{s.Name} {s.Surname}",
                Patronymic = s.Patronymic,
                GroupId = s.GroupId,
                GroupName = s.GroupName,
                TotalPoints = total,
                GradeCategory = GetGradeCategory(avg),
                AbsenceCount = absenceCount,
                TotalLessons = totalLessons,
                MissingHomeworkCount = missingHomeworkCount,
                ConsecutiveAbsences = consecutiveAbsences2,
                AverageGrade = avg
            });
        }

        return result.ToArray();
    }

    private async Task<(int Total, double Avg)> CalculateStudentPointsAsync(Guid studentId)
    {
        var hwGrades = await _context.HomeworkSubmissions
            .Where(h => h.StudentId == studentId && h.Point != null)
            .Select(h => h.Point!.Value)
            .ToArrayAsync();

        var examGrades = await _context.ExamSubmissions
            .Where(e => e.StudentId == studentId && e.Grade != null)
            .Select(e => e.Grade!.Value)
            .ToArrayAsync();

        var lessonGrades = await _context.LessonAttendances
            .Where(la => la.StudentId == studentId && la.Mark != null)
            .Select(la => la.Mark!.Value)
            .ToArrayAsync();

        var allGrades = hwGrades.Concat(examGrades).Concat(lessonGrades).ToArray();
        var total = allGrades.Sum();
        var avg = allGrades.Length > 0 ? allGrades.Average() : 0.0;

        return (total, avg);
    }

    public async Task<PointsHistoryItemModel[]> GetPointsHistoryAsync(Guid studentId)
    {
        var homeworkEvents = await _context.HomeworkSubmissions
            .Where(h => h.StudentId == studentId && h.Point != null)
            .Select(h => new PointsHistoryItemModel
            {
                Source = "Homework",
                Label = h.Homework!.Title,
                Points = h.Point!.Value,
                Date = BakuTimeConverter.ToBaku(h.GradedAt ?? h.Created)
            })
            .ToListAsync();

        var examEvents = await _context.ExamSubmissions
            .Where(e => e.StudentId == studentId && e.Grade != null)
            .Select(e => new PointsHistoryItemModel
            {
                Source = "Exam",
                Label = e.Exam!.Title,
                Points = e.Grade!.Value,
                Date = BakuTimeConverter.ToBaku(e.GradedAt ?? e.SubmittedAt)
            })
            .ToListAsync();

        // Lessons carry only a DateOnly and a nullable Topic. Pull the raw fields
        // first, then build the label and DateOnly→DateTime conversion in memory
        // (EF can't translate DateOnly.ToDateTime).
        var lessonRows = await _context.LessonAttendances
            .Where(la => la.StudentId == studentId && la.Mark != null)
            .Select(la => new { la.Lesson.Topic, la.Lesson.Date, Mark = la.Mark!.Value })
            .ToListAsync();

        var lessonEvents = lessonRows.Select(row => new PointsHistoryItemModel
        {
            Source = "Lesson",
            Label = row.Topic ?? $"Lesson — {row.Date:dd.MM.yyyy}",
            Points = row.Mark,
            Date = row.Date.ToDateTime(TimeOnly.MinValue)
        });

        return homeworkEvents
            .Concat(examEvents)
            .Concat(lessonEvents)
            .OrderByDescending(item => item.Date)
            .ToArray();
    }

    private static string GetGradeCategory(double avgGrade) => avgGrade switch
    {
        <= 0 => "Poor",
        <= 5 => "Poor",
        <= 8 => "Average",
        <= 10 => "Good",
        _ => "Excellent"
    };

    private async Task<Group> ResolveTargetGroupForNewStudentAsync(Guid? requestedGroupId)
    {
        if (requestedGroupId.HasValue)
        {
            return await _context.Groups.FirstOrDefaultAsync(group => group.Id == requestedGroupId.Value)
                ?? throw new GroupNotFoundException(requestedGroupId.Value);
        }

        return await EnsureDefaultGroupWithCapacityAsync();
    }

    private async Task<Group> EnsureDefaultGroupWithCapacityAsync()
    {
        var current = await _context.Groups
            .Where(group => group.IsDefault)
            .OrderBy(group => group.Created)
            .FirstOrDefaultAsync();

        if (current is null)
            throw new GroupNotFoundException();

        var count = await _context.Students.CountAsync(student => student.GroupId == current.Id);
        if (count < current.MaxStudent)
            return current;

        current.IsDefault = false;
        var next = new Group($"Default {DateTime.UtcNow:yyyyMMdd-HHmmss}")
        {
            IsDefault = true,
            MaxStudent = current.MaxStudent
        };
        _context.Groups.Add(next);
        await _context.SaveChangesAsync();
        return next;
    }
}
