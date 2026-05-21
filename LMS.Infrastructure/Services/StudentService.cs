using LMS.Application.Constants;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class StudentService(
    ApplicationDbContext context,
    IPasswordService passwordService) : IStudentService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IPasswordService _passwordService = passwordService;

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

    public async Task<StudentModel> GetStudentByIdAsync(Guid studentId)
    {
        var student = await _context.Students
            .Include(student => student.Group)
                .ThenInclude(g => g!.Faculty)
            .AsNoTracking()
            .Where(student => student.Id == studentId)
            .Select(student => student.MapToModel())
            .FirstOrDefaultAsync();

        return student ?? throw new StudentNotFoundException(studentId);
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

    public async Task CreateStudentAsync(CreateStudentRequest request)
    {
        var group = await ResolveTargetGroupForNewStudentAsync(request.GroupId);

        var emailExists = await _context.Users
            .AsNoTracking()
            .AnyAsync(user => user.Email == request.Email);

        if (emailExists)
            throw new StudentAlreadyExistsException(request.Email!);

        var hashedPassword = _passwordService.HashPassword(request.Password!);
        var newStudent = new Student(request.Name!, request.Surname!, request.Email!, hashedPassword)
        {
            GroupId = group.Id,
            Group = group
        };

        _context.Students.Add(newStudent);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateStudentAsync(Guid studentId, UpdateStudentRequest request)
    {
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

    public async Task DeleteStudentAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        _context.Students.Remove(student);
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
        await _context.SaveChangesAsync();
    }

    public async Task RemoveStudentFromGroupAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var defaultGroup = await EnsureDefaultGroupWithCapacityAsync();
        student.GroupId = defaultGroup.Id;
        student.GroupEnrolledAt = DateOnly.FromDateTime(DateTime.UtcNow);
        await _context.SaveChangesAsync();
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

        student.GraduatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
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
                MissingHomeworkCount = missingHomeworkCount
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
                MissingHomeworkCount = missingHomeworkCount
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
