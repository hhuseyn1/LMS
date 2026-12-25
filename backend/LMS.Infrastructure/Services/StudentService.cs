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
    IAccessService accessService,
    IUserService userService,
    ILogger<StudentService> logger) : IStudentService
{
    private readonly IAccessService _accessService = accessService;
    private readonly IUserService _users = userService;
    private readonly ApplicationDbContext _context = context;
    private readonly IPasswordService _passwordService = passwordService;
    private readonly ILogger<StudentService> _logger = logger;

    private const int AbsenceStreakWindowDays = 180;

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
            .ApplyILikeFilter(filterBy, filterValue, QueryFields.Person);

        if (facultyId.HasValue)
            query = query.Where(s => s.Group != null && s.Group.FacultyId == facultyId.Value);

        var count = await query.CountAsync();

        var items = await query
            .ApplyOrderBy(orderBy, isDescending, QueryFields.Person)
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
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireEmailLockAsync(request.Email!);
        await _context.Database.AcquireScheduleLocksAsync(groupId: request.GroupId ?? Guid.Empty);

        var group = await _context.Groups
            .Include(g => g.Faculty)
            .FirstOrDefaultAsync(g => g.Id == request.GroupId);

        if (group is not null)
        {
            await EnsureGroupHasCapacityAsync(group.Id, group.MaxStudent);
        }
        else
        {
            group = await ResolveTargetGroupForNewStudentAsync(request.GroupId);
            await _context.Database.AcquireScheduleLocksAsync(groupId: group.Id);
        }

        if (group.Faculty?.BasePrice == null)
            throw new ParameterValidationException("GroupId",
                "The faculty for this group does not have a base price configured. Please set it in Faculty settings.");

        var existing = await _context.WithEmail(request.Email!)
            .AsNoTracking()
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
        var newStudent = new Student(request.Name!, request.Surname!, UserEmailExtensions.NormalizeEmail(request.Email!), hashedPassword)
        {
            Id = Guid.NewGuid(),
            GroupId = group.Id,
            Group = group,
            Patronymic = string.IsNullOrWhiteSpace(request.Patronymic) ? null : request.Patronymic.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim()
        };

        var basePrice = group.Faculty.BasePrice.Value;
        var discountedTotal = basePrice * (1m - plan.DiscountPercentage / 100m);
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var count = (int)Math.Ceiling((double)plan.TotalDurationMonths / plan.IntervalMonths);
        var installmentAmounts = InstallmentMath.Split(discountedTotal, count);

        var installments = Enumerable.Range(0, count)
            .Select(i => new PaymentInstallment
            {
                Id = Guid.NewGuid(),
                DueDate = startDate.AddMonths(i * plan.IntervalMonths),
                Amount = installmentAmounts[i],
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

        _context.StudentGroupHistories.Add(new StudentGroupHistory
        {
            Id = Guid.NewGuid(),
            StudentId = newStudent.Id,
            GroupId = group.Id,
            JoinedAt = DateTime.UtcNow,
            Created = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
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
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var pendingInstallments = await _context.PaymentInstallments
            .Where(i => i.PaymentSchedule.StudentId == studentId && i.PaidAt == null && i.CancelledAt == null)
            .ToListAsync();

        if (pendingInstallments.Count > 0)
        {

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
        await transaction.CommitAsync();
        await _users.DeleteUserSessionsAsync(studentId);
    }

    public async Task ReactivateStudentAsync(string email, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ParameterValidationException("email", "Email is required to reactivate a student.");

        var normalizedEmail = UserEmailExtensions.NormalizeEmail(email);
        var student = await _context.Students
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(student => student.Email.ToLower() == normalizedEmail && student.IsDeleted)
            ?? throw new StudentNotFoundException(Guid.Empty);

        // The old password may be months old or known to others, so it does not come back with the account.
        student.Password = _passwordService.HashPassword(newPassword);
        student.IsDeleted = false;
        student.DeletedAt = null;
        await _context.SaveChangesAsync();
    }

    public async Task AssignStudentToGroupAsync(Guid studentId, Guid groupId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireScheduleLocksAsync(groupId: groupId);

        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        await EnsureGroupHasCapacityAsync(group.Id, group.MaxStudent, excludeStudentId: studentId);

        student.GroupId = groupId;
        await RecordGroupChangeAsync(studentId, groupId);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task EnsureGroupHasCapacityAsync(Guid groupId, int maxStudent, Guid? excludeStudentId = null)
    {
        var currentCount = await _context.Students
            .CountAsync(student => student.GroupId == groupId && student.Id != excludeStudentId);

        if (currentCount >= maxStudent)
            throw new GroupCapacityExceededException(groupId, maxStudent);
    }

    public async Task RemoveStudentFromGroupAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireScheduleLocksAsync(groupId: Guid.Empty);

        var defaultGroup = await EnsureDefaultGroupWithCapacityAsync();
        await _context.Database.AcquireScheduleLocksAsync(groupId: defaultGroup.Id);

        student.GroupId = defaultGroup.Id;
        await RecordGroupChangeAsync(studentId, defaultGroup.Id);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task RecordGroupChangeAsync(Guid studentId, Guid? newGroupId)
    {

        var now = DateTime.UtcNow;

        var openRecord = await _context.StudentGroupHistories
            .FirstOrDefaultAsync(history => history.StudentId == studentId && history.LeftAt == null);

        if (openRecord is not null)
        {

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

        return await _context.StudentGroupHistories
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(history => history.StudentId == studentId)
            .OrderByDescending(history => history.JoinedAt)
            .Select(history => new GroupHistoryItemModel
            {
                GroupId = history.GroupId,
                GroupName = history.Group != null ? history.Group.Name : null,
                JoinedAt = BakuTimeConverter.ToBaku(history.JoinedAt),
                LeftAt = BakuTimeConverter.ToBaku(history.LeftAt)
            })
            .ToArrayAsync();
    }

    public async Task<GraduationSnapshotModel> GetGraduationSnapshotAsync(Guid studentId)
    {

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

    public async Task<GradeAuditModel[]> GetGradeHistoryAsync(Guid studentId)
    {
        if (!await _context.Students.AnyAsync(student => student.Id == studentId))
            throw new StudentNotFoundException(studentId);

        var rows = await _context.GradeAudits
            .AsNoTracking()
            .Where(audit => audit.StudentId == studentId)
            .OrderByDescending(audit => audit.Created)
            .Take(500)
            .ToArrayAsync();

        return rows.Select(audit => new GradeAuditModel
        {
            Id = audit.Id,
            Kind = audit.Kind,
            TargetId = audit.TargetId,
            ChangedById = audit.ChangedById,
            OldValue = audit.OldValue,
            NewValue = audit.NewValue,
            Reason = audit.Reason,
            Created = BakuTimeConverter.ToBaku(audit.Created)
        }).ToArray();
    }

    public async Task<StudentRankingModel[]> GetGroupRankingForCallerAsync(Guid groupId, Guid callerId, Roles callerRole)
    {
        await _accessService.EnsureGroupAccessAsync(groupId, callerId, callerRole);

        return await GetGroupRankingAsync(groupId);
    }

    public async Task<StudentRankingModel[]> GetGroupRankingAsync(Guid groupId)
    {
        var studentIds = await _context.Students
            .AsNoTracking()
            .Where(s => s.GroupId == groupId && s.Disabled == null && s.GraduatedAt == null)
            .Select(s => new { s.Id, s.Name, s.Surname, s.Patronymic, s.PhotoUrl })
            .ToArrayAsync();

        var points = await CalculatePointsAsync(studentIds.Select(student => student.Id).ToArray());

        var ranked = studentIds
            .Select(s => (s.Id, s.Name, s.Surname, s.Patronymic, Photo: s.PhotoUrl, points[s.Id].Total, points[s.Id].Avg))
            .ToList();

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

        var points = await CalculatePointsAsync(studentIds.Select(student => student.Id).ToArray());

        var ranked = studentIds
            .Select(s => (s.Id, s.Name, s.Surname, s.Patronymic, Photo: s.PhotoUrl, points[s.Id].Total, points[s.Id].Avg))
            .ToList();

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

        return WithoutLevels(await GetGroupRankingAsync(student.GroupId.Value));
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

        return WithoutLevels(await GetFacultyRankingAsync(facultyId.Value));
    }

    private static StudentRankingModel[] WithoutLevels(StudentRankingModel[] ranking)
    {
        foreach (var entry in ranking)
            entry.GradeCategory = null;

        return ranking;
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

    public async Task<Page<StudentWatchlistItemModel>> GetWatchlistAsync(Guid? groupId, int skip = 0, int take = 15)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxWatchlistPageSize);
        if (take == 0)
            return new Page<StudentWatchlistItemModel>();

        var studentsQuery = _context.Students
            .AsNoTracking()
            .Where(s => s.Disabled == null && s.GraduatedAt == null);

        if (groupId.HasValue)
            studentsQuery = studentsQuery.Where(s => s.GroupId == groupId.Value);

        return await BuildWatchlistPageAsync(studentsQuery, skip, take);
    }

    public async Task<Page<StudentWatchlistItemModel>> GetTeacherWatchlistAsync(Guid teacherId, int skip = 0, int take = 15)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxWatchlistPageSize);
        if (take == 0)
            return new Page<StudentWatchlistItemModel>();

        var groupIds = await _context.Groups
            .AsNoTracking()
            .Where(g => g.Teachers.Any(t => t.Id == teacherId))
            .Select(g => g.Id)
            .ToArrayAsync();

        if (groupIds.Length == 0)
            return new Page<StudentWatchlistItemModel>();

        var studentsQuery = _context.Students
            .AsNoTracking()
            .Where(s => s.Disabled == null && s.GraduatedAt == null && s.GroupId.HasValue && groupIds.Contains(s.GroupId!.Value));

        return await BuildWatchlistPageAsync(studentsQuery, skip, take);
    }

    private async Task<Page<StudentWatchlistItemModel>> BuildWatchlistPageAsync(IQueryable<Student> studentsQuery, int skip, int take)
    {
        var count = await studentsQuery.CountAsync();
        if (count == 0)
            return new Page<StudentWatchlistItemModel>();

        var pageStudents = await studentsQuery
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
            .Skip(skip)
            .Take(take)
            .ToArrayAsync();

        var studentIds = pageStudents.Select(s => s.Id).ToArray();
        var groupIds = pageStudents.Where(s => s.GroupId.HasValue).Select(s => s.GroupId!.Value).Distinct().ToArray();
        var now = DateTime.UtcNow;

        var attendanceStats = await _context.LessonAttendances
            .Where(la => studentIds.Contains(la.StudentId))
            .GroupBy(la => la.StudentId)
            .Select(g => new
            {
                StudentId = g.Key,
                Total = g.Count(),
                Absences = g.Count(x => x.Status == AttendanceStatus.Absent)
            })
            .ToDictionaryAsync(x => x.StudentId, x => x);

        var homeworkCountByGroup = await _context.Homeworks
            .Where(hw => groupIds.Contains(hw.GroupId) && hw.Deadline < now)
            .GroupBy(hw => hw.GroupId)
            .Select(g => new { GroupId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GroupId, x => x.Count);

        var submittedCountByStudent = await _context.HomeworkSubmissions
            .Where(sub => studentIds.Contains(sub.StudentId) && sub.Homework!.Deadline < now && groupIds.Contains(sub.Homework.GroupId))
            .GroupBy(sub => sub.StudentId)
            .Select(g => new { StudentId = g.Key, Count = g.Select(x => x.HomeworkId).Distinct().Count() })
            .ToDictionaryAsync(x => x.StudentId, x => x.Count);

        var hwPoints = await _context.HomeworkSubmissions
            .Where(h => studentIds.Contains(h.StudentId) && h.Point != null)
            .GroupBy(h => h.StudentId)
            .Select(g => new { StudentId = g.Key, Sum = g.Sum(x => x.Point!.Value), Count = g.Count() })
            .ToDictionaryAsync(x => x.StudentId, x => x);

        var examPoints = await _context.ExamSubmissions
            .Where(e => studentIds.Contains(e.StudentId))
            .CountedForPoints(_context)
            .GroupBy(e => e.StudentId)
            .Select(g => new { StudentId = g.Key, Sum = g.Sum(x => x.Grade!.Value), Count = g.Count() })
            .ToDictionaryAsync(x => x.StudentId, x => x);

        var lessonPoints = await _context.LessonAttendances
            .Where(la => studentIds.Contains(la.StudentId) && la.Mark != null)
            .GroupBy(la => la.StudentId)
            .Select(g => new { StudentId = g.Key, Sum = g.Sum(x => x.Mark!.Value), Count = g.Count() })
            .ToDictionaryAsync(x => x.StudentId, x => x);

        // Only the latest months matter for an absence streak, and only the status is needed.
        var streakWindowStart = BakuTimeConverter.Today.AddDays(-AbsenceStreakWindowDays);

        var attendanceHistory = await _context.LessonAttendances
            .AsNoTracking()
            .Where(la => studentIds.Contains(la.StudentId) && la.Lesson.Date >= streakWindowStart)
            .OrderByDescending(la => la.Lesson.Date)
            .ThenByDescending(la => la.Lesson.StartTime)
            .Select(la => new { la.StudentId, la.Status })
            .ToArrayAsync();

        var historyByStudent = attendanceHistory.ToLookup(la => la.StudentId);

        var items = pageStudents.Select(s =>
        {
            attendanceStats.TryGetValue(s.Id, out var att);
            var totalLessons = att?.Total ?? 0;
            var absenceCount = att?.Absences ?? 0;

            var missingHomeworkCount = 0;
            if (s.GroupId.HasValue)
            {
                var groupHomeworkCount = homeworkCountByGroup.GetValueOrDefault(s.GroupId.Value);
                var submittedCount = submittedCountByStudent.GetValueOrDefault(s.Id);
                missingHomeworkCount = Math.Max(0, groupHomeworkCount - submittedCount);
            }

            var consecutiveAbsences = 0;
            foreach (var a in historyByStudent[s.Id])
            {
                if (a.Status == AttendanceStatus.Absent) consecutiveAbsences++;
                else break;
            }

            hwPoints.TryGetValue(s.Id, out var hw);
            examPoints.TryGetValue(s.Id, out var exam);
            lessonPoints.TryGetValue(s.Id, out var lesson);

            var totalPoints = (hw?.Sum ?? 0) + (exam?.Sum ?? 0) + (lesson?.Sum ?? 0);
            var gradeCount = (hw?.Count ?? 0) + (exam?.Count ?? 0) + (lesson?.Count ?? 0);
            var avg = gradeCount > 0 ? (double)totalPoints / gradeCount : 0.0;

            return new StudentWatchlistItemModel
            {
                StudentId = s.Id,
                FullName = $"{s.Name} {s.Surname}",
                Patronymic = s.Patronymic,
                GroupId = s.GroupId,
                GroupName = s.GroupName,
                TotalPoints = totalPoints,
                GradeCategory = GetGradeCategory(avg),
                AbsenceCount = absenceCount,
                TotalLessons = totalLessons,
                MissingHomeworkCount = missingHomeworkCount,
                ConsecutiveAbsences = consecutiveAbsences,
                AverageGrade = avg
            };
        }).ToArray();

        return new Page<StudentWatchlistItemModel>
        {
            Count = count,
            Items = items,
            HasMore = skip + items.Length < count
        };
    }

    private async Task<(int Total, double Avg)> CalculateStudentPointsAsync(Guid studentId)
    {
        var points = await CalculatePointsAsync([studentId]);

        return points.GetValueOrDefault(studentId);
    }

    /// <remarks>Three grouped queries for any number of students, instead of three per student.</remarks>
    private async Task<Dictionary<Guid, (int Total, double Avg)>> CalculatePointsAsync(IReadOnlyCollection<Guid> studentIds)
    {
        if (studentIds.Count == 0)
            return [];

        var homework = await _context.HomeworkSubmissions
            .Where(h => studentIds.Contains(h.StudentId) && h.Point != null)
            .GroupBy(h => h.StudentId)
            .Select(g => new { StudentId = g.Key, Sum = g.Sum(x => x.Point!.Value), Count = g.Count() })
            .ToListAsync();

        var exams = await _context.ExamSubmissions
            .Where(e => studentIds.Contains(e.StudentId))
            .CountedForPoints(_context)
            .GroupBy(e => e.StudentId)
            .Select(g => new { StudentId = g.Key, Sum = g.Sum(x => x.Grade!.Value), Count = g.Count() })
            .ToListAsync();

        var lessons = await _context.LessonAttendances
            .Where(la => studentIds.Contains(la.StudentId) && la.Mark != null)
            .GroupBy(la => la.StudentId)
            .Select(g => new { StudentId = g.Key, Sum = g.Sum(x => x.Mark!.Value), Count = g.Count() })
            .ToListAsync();

        var totals = new Dictionary<Guid, (int Sum, int Count)>();

        foreach (var row in homework.Select(x => (x.StudentId, x.Sum, x.Count))
                     .Concat(exams.Select(x => (x.StudentId, x.Sum, x.Count)))
                     .Concat(lessons.Select(x => (x.StudentId, x.Sum, x.Count))))
        {
            var (sum, count) = totals.GetValueOrDefault(row.StudentId);
            totals[row.StudentId] = (sum + row.Sum, count + row.Count);
        }

        return studentIds.ToDictionary(
            id => id,
            id =>
            {
                var (sum, count) = totals.GetValueOrDefault(id);
                return (sum, count > 0 ? (double)sum / count : 0.0);
            });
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
            .Where(e => e.StudentId == studentId)
            .CountedForPoints(_context)
            .Select(e => new PointsHistoryItemModel
            {
                Source = "Exam",
                Label = e.Exam!.Title,
                Points = e.Grade!.Value,
                Date = BakuTimeConverter.ToBaku(e.GradedAt ?? e.SubmittedAt)
            })
            .ToListAsync();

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
