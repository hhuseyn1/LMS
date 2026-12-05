using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Context;

/// <summary>
/// Fills a Development database with realistic data on top of <see cref="DbSeeder"/>: students in every group,
/// teacher-group links, a weekly timetable with past and future lessons, attendance and marks, homework in every
/// state (open, overdue, submitted, graded, rejected), exams, payments, marketplace items, news, reviews and a quiz.
/// Each section checks for its own rows by natural key (email, name, title) before inserting, so running it again
/// adds nothing and running it against a partly seeded database fills in only what is missing.
/// </summary>
public static class DemoDataSeeder
{
    private const string StudentPassword = "Student123!";
    private const string TeacherPassword = "Teacher123!";

    // A fixed seed keeps attendance, marks and reviews the same on every fresh database.
    private static readonly Random Rng = new(20261120);

    public static async Task SeedAsync(ApplicationDbContext context, IPasswordService passwordService)
    {
        var admin = await context.Admins.FirstOrDefaultAsync();
        if (admin is null)
            return; // DbSeeder did not run, so the base data this builds on is missing.

        var groups = await context.Groups.Include(group => group.Teachers).ToDictionaryAsync(group => group.Name);
        if (!groups.TryGetValue("Default", out var defaultGroup)
            || !groups.TryGetValue("Group A", out var groupA)
            || !groups.TryGetValue("Group B", out var groupB)
            || !groups.TryGetValue("Group C", out var groupC))
            return;

        var teachers = await SeedTeachersAsync(context, passwordService);
        var teacher1 = teachers["teacher1@lms.net"];
        var teacher2 = teachers["teacher2@lms.net"];
        var teacher3 = teachers["teacher3@lms.net"];
        var teacher4 = teachers["teacher4@lms.net"];

        LinkTeacher(defaultGroup, teacher1);
        LinkTeacher(groupA, teacher1);
        LinkTeacher(groupA, teacher2);
        LinkTeacher(groupB, teacher2);
        LinkTeacher(groupB, teacher3);
        LinkTeacher(groupC, teacher4);

        // DbSeeder leaves MaxStudent at 0 on the non-default groups, which blocks adding a student to them by hand.
        foreach (var group in new[] { groupA, groupB, groupC }.Where(group => group.MaxStudent == 0))
            group.MaxStudent = 20;

        await SeedStudentsAsync(context, passwordService, admin, groupA, groupB, groupC);
        await context.SaveChangesAsync();

        var studentsByGroup = (await context.Students.Where(student => student.GroupId != null && !student.IsDeleted).ToListAsync())
            .GroupBy(student => student.GroupId!.Value)
            .ToDictionary(grouping => grouping.Key, grouping => grouping.OrderBy(student => student.Email).ToList());
        List<Student> StudentsOf(Group group) => studentsByGroup.GetValueOrDefault(group.Id) ?? [];

        var rooms = await context.Rooms.OrderBy(room => room.Name).ToListAsync();
        if (rooms.Count < 3)
            return;

        await SeedScheduleAsync(context, defaultGroup, teacher1, rooms[0], new TimeSpan(9, 0, 0),
            [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday], WebDevTopics);
        await SeedScheduleAsync(context, groupA, teacher2, rooms[1], new TimeSpan(14, 0, 0),
            [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday], DsaTopics);
        await SeedScheduleAsync(context, groupB, teacher3, rooms[2], new TimeSpan(14, 0, 0),
            [DayOfWeek.Tuesday, DayOfWeek.Thursday], SecurityTopics);
        await SeedScheduleAsync(context, groupC, teacher4, rooms[1], new TimeSpan(18, 30, 0),
            [DayOfWeek.Tuesday, DayOfWeek.Saturday], DesignTopics);
        await context.SaveChangesAsync();

        foreach (var group in new[] { defaultGroup, groupA, groupB, groupC })
            await SeedAttendanceAndReviewsAsync(context, group, StudentsOf(group));
        await context.SaveChangesAsync();

        await SeedHomeworkAsync(context, defaultGroup, teacher1, StudentsOf(defaultGroup), WebDevHomework);
        await SeedHomeworkAsync(context, groupA, teacher2, StudentsOf(groupA), DsaHomework);
        await SeedHomeworkAsync(context, groupB, teacher3, StudentsOf(groupB), SecurityHomework);
        await SeedHomeworkAsync(context, groupC, teacher4, StudentsOf(groupC), DesignHomework);
        await context.SaveChangesAsync();

        await SeedExamsAsync(context, defaultGroup, groupA, teacher1, StudentsOf(defaultGroup));
        await SeedStudentCommentsAsync(context, teacher1, teacher3, StudentsOf(defaultGroup), StudentsOf(groupB));
        await SeedMarketAsync(context, StudentsOf(defaultGroup));
        await SeedNewsAsync(context);
        await SeedQuizAsync(context, defaultGroup, teacher1);
        await context.SaveChangesAsync();
    }

    // ---------------------------------------------------------------- people

    private static async Task<Dictionary<string, Teacher>> SeedTeachersAsync(ApplicationDbContext context, IPasswordService passwordService)
    {
        var wanted = new (string Email, string Name, string Surname, string Phone)[]
        {
            ("teacher1@lms.net", "Teacher", "One", "+994501110001"),
            ("teacher2@lms.net", "Teacher", "Two", "+994501110002"),
            ("teacher3@lms.net", "Rashad", "Aliyev", "+994501110003"),
            ("teacher4@lms.net", "Nigar", "Hasanova", "+994501110004"),
        };

        var existing = await context.Teachers.Include(teacher => teacher.MyGroups).ToDictionaryAsync(teacher => teacher.Email);
        string? hash = null;
        foreach (var (email, name, surname, phone) in wanted)
        {
            if (existing.ContainsKey(email))
                continue;
            hash ??= passwordService.HashPassword(TeacherPassword);
            var teacher = new Teacher(name, surname, email, hash) { PhoneNumber = phone };
            context.Teachers.Add(teacher);
            existing[email] = teacher;
        }
        return existing;
    }

    private static void LinkTeacher(Group group, Teacher teacher)
    {
        if (group.Teachers.All(linked => linked.Id != teacher.Id))
            group.Teachers.Add(teacher);
    }

    private static readonly (string Name, string Surname, string Group)[] NewStudents =
    [
        ("Aysel", "Mammadova", "Group A"),
        ("Murad", "Guliyev", "Group A"),
        ("Leyla", "Huseynova", "Group A"),
        ("Elvin", "Ismayilov", "Group A"),
        ("Sabina", "Karimova", "Group A"),
        ("Tural", "Abbasov", "Group A"),
        ("Nurlan", "Rzayev", "Group B"),
        ("Gunel", "Bayramova", "Group B"),
        ("Farid", "Mustafayev", "Group B"),
        ("Zahra", "Safarova", "Group B"),
        ("Kamran", "Jafarov", "Group B"),
        ("Lala", "Quliyeva", "Group C"),
        ("Orkhan", "Nasirov", "Group C"),
        ("Fidan", "Aghayeva", "Group C"),
        ("Rauf", "Hajiyev", "Group C"),
    ];

    private static async Task SeedStudentsAsync(ApplicationDbContext context, IPasswordService passwordService, Admin admin,
        Group groupA, Group groupB, Group groupC)
    {
        var existingEmails = (await context.Users.Select(user => user.Email).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var groupsByName = new Dictionary<string, Group> { ["Group A"] = groupA, ["Group B"] = groupB, ["Group C"] = groupC };
        var tracks = await context.Tracks.ToDictionaryAsync(track => track.Name);
        var plans = await context.PaymentPlanTypes.ToDictionaryAsync(plan => plan.Name);
        var faculties = await context.Faculties.ToDictionaryAsync(faculty => faculty.Id);
        var today = BakuTimeConverter.Today;
        string? hash = null;

        for (var index = 0; index < NewStudents.Length; index++)
        {
            var (name, surname, groupName) = NewStudents[index];
            var email = $"{name}.{surname}@lms.net".ToLowerInvariant();
            if (existingEmails.Contains(email))
                continue;

            var group = groupsByName[groupName];
            hash ??= passwordService.HashPassword(StudentPassword);
            var student = new Student(name, surname, email, hash)
            {
                GroupId = group.Id,
                PhoneNumber = $"+99455{2000000 + index:D7}",
                Created = DateTime.UtcNow.AddDays(-75)
            };
            context.Students.Add(student);

            var trackName = groupName switch
            {
                "Group B" => "Cybersecurity Track",
                "Group C" => "Design Track",
                _ => "Software Engineering Track"
            };
            if (tracks.TryGetValue(trackName, out var track))
            {
                context.StudentTrackEnrollments.Add(new StudentTrackEnrollment
                {
                    Id = Guid.NewGuid(),
                    StudentId = student.Id,
                    TrackId = track.Id,
                    EnrolledAt = DateTime.UtcNow.AddDays(-75),
                    Created = DateTime.UtcNow.AddDays(-75)
                });
            }

            var basePrice = group.FacultyId is { } facultyId && faculties.TryGetValue(facultyId, out var faculty) ? faculty.BasePrice ?? 1200m : 1200m;
            // Spread the students over the three plan types, and give two of them a payment problem to look at.
            var planName = (index % 3) switch { 0 => "Monthly", 1 => "Quarterly", _ => "Full Payment" };
            plans.TryGetValue(planName, out var plan);
            context.PaymentSchedules.Add(BuildSchedule(student, admin, plan, basePrice, today, index));
        }
    }

    private static PaymentSchedule BuildSchedule(Student student, Admin admin, PaymentPlanType? plan, decimal basePrice, DateOnly today, int index)
    {
        var interval = plan?.IntervalMonths ?? 1;
        var duration = plan?.TotalDurationMonths ?? 6;
        var discount = plan?.DiscountPercentage ?? 0m;
        var count = Math.Max(1, duration / interval);
        var total = basePrice * (1 - discount / 100m);
        var amount = Math.Round(total / count, 2);
        var start = today.AddMonths(-2).AddDays(-5);

        var schedule = new PaymentSchedule
        {
            Id = Guid.NewGuid(),
            StudentId = student.Id,
            Description = $"{plan?.Name ?? "Monthly"} plan",
            CreatedById = admin.Id,
            PaymentPlanTypeId = plan?.Id,
            BaseCoursePrice = basePrice,
            DiscountPct = discount,
            Created = DateTime.UtcNow.AddDays(-75)
        };

        for (var i = 0; i < count; i++)
        {
            var due = start.AddMonths(i * interval);
            var installment = new PaymentInstallment
            {
                Id = Guid.NewGuid(),
                PaymentScheduleId = schedule.Id,
                DueDate = due,
                Amount = amount,
                Label = count == 1 ? "Full payment" : $"Installment {i + 1} of {count}",
                Created = DateTime.UtcNow.AddDays(-75)
            };

            if (due < today)
            {
                // Student 4 (Elvin) is 4 days late on the latest one: shows a reminder but stays under the freeze limit.
                // Everyone else has paid what was due.
                var isLatestPast = due.AddMonths(interval) >= today;
                if (index == 3 && isLatestPast)
                    installment.DueDate = today.AddDays(-4);
                else
                    installment.PaidAt = due.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc).AddDays(-1);
            }

            schedule.Installments.Add(installment);
        }

        return schedule;
    }

    // -------------------------------------------------------------- schedule

    private static async Task SeedScheduleAsync(ApplicationDbContext context, Group group, Teacher teacher, Room room,
        TimeSpan start, DayOfWeek[] days, string[] topics)
    {
        if (await context.GroupScheduleRules.AnyAsync(rule => rule.GroupId == group.Id))
            return;

        var today = BakuTimeConverter.Today;
        var validFrom = today.AddDays(-35);
        var validTo = today.AddDays(56);
        var duration = TimeSpan.FromMinutes(90);
        var lessons = new List<Lesson>();

        foreach (var day in days)
        {
            var rule = new GroupScheduleRule
            {
                Id = Guid.NewGuid(),
                GroupId = group.Id,
                DayOfWeek = day,
                StartTime = start,
                Duration = duration,
                RoomId = room.Id,
                MainTeacherId = teacher.Id,
                ValidFrom = validFrom,
                ValidTo = validTo,
                Created = DateTime.UtcNow.AddDays(-36)
            };
            context.GroupScheduleRules.Add(rule);

            for (var date = validFrom; date <= validTo; date = date.AddDays(1))
            {
                if (date.DayOfWeek != day)
                    continue;
                lessons.Add(new Lesson
                {
                    Id = Guid.NewGuid(),
                    GroupId = group.Id,
                    Date = date,
                    StartTime = start,
                    Duration = duration,
                    RoomId = room.Id,
                    MainTeacherId = teacher.Id,
                    ScheduleRuleId = rule.Id,
                    Created = DateTime.UtcNow.AddDays(-36)
                });
            }
        }

        lessons = lessons.OrderBy(lesson => lesson.Date).ToList();
        for (var i = 0; i < lessons.Count; i++)
            lessons[i].Topic = topics[i % topics.Length];

        // One cancelled lesson last week and one upcoming lesson with a note, so both states show in the timetable.
        var cancelled = lessons.LastOrDefault(lesson => lesson.Date < today.AddDays(-3));
        if (cancelled is not null)
        {
            cancelled.IsCancelled = true;
            cancelled.Note = "Cancelled: teacher at a conference";
        }
        var noted = lessons.FirstOrDefault(lesson => lesson.Date > today.AddDays(2));
        if (noted is not null)
            noted.Note = "Bring your laptop charged";

        context.Lessons.AddRange(lessons);
    }

    private static async Task SeedAttendanceAndReviewsAsync(ApplicationDbContext context, Group group, List<Student> students)
    {
        if (students.Count == 0)
            return;

        var now = BakuTimeConverter.Now;
        var today = DateOnly.FromDateTime(now);
        var pastLessons = await context.Lessons
            .Where(lesson => lesson.GroupId == group.Id && !lesson.IsCancelled && lesson.Date <= today)
            .OrderBy(lesson => lesson.Date)
            .ToListAsync();
        pastLessons = pastLessons
            .Where(lesson => lesson.Date < today || lesson.StartTime + lesson.Duration < now.TimeOfDay)
            .ToList();
        if (pastLessons.Count == 0)
            return;

        var lessonIds = pastLessons.Select(lesson => lesson.Id).ToList();
        // Only on the first run for the group, so lessons a teacher left unmarked are not filled in on a later restart.
        var marked = await context.LessonAttendances.AnyAsync(attendance => lessonIds.Contains(attendance.LessonId));
        var reviewed = await context.TeacherReviews.AnyAsync(review => lessonIds.Contains(review.LessonId));

        // Yesterday's and today's lessons are left without attendance, so a teacher has something to mark.
        foreach (var lesson in pastLessons.Where(lesson => !marked && lesson.Date < today.AddDays(-1)))
        {
            foreach (var student in students)
            {
                var roll = Rng.Next(100);
                var status = roll switch
                {
                    < 78 => AttendanceStatus.Present,
                    < 88 => AttendanceStatus.Late,
                    < 96 => AttendanceStatus.Absent,
                    _ => AttendanceStatus.QB
                };
                int? mark = (status is AttendanceStatus.Present or AttendanceStatus.Late) && Rng.Next(100) < 60
                    ? Rng.Next(6, 13)
                    : null;
                context.LessonAttendances.Add(new LessonAttendance
                {
                    LessonId = lesson.Id,
                    StudentId = student.Id,
                    Status = status,
                    Mark = mark,
                    Note = status == AttendanceStatus.Late ? "Arrived 15 minutes late" : null,
                    Created = lesson.Date.ToDateTime(TimeOnly.FromTimeSpan(lesson.StartTime), DateTimeKind.Utc)
                });
            }
        }

        if (reviewed)
            return;

        // A handful of reviews on older lessons. The newest finished lesson is left unreviewed so a student can try it.
        var reviewable = pastLessons.Take(Math.Max(0, pastLessons.Count - 1)).ToList();
        var comments = new[]
        {
            "Clear explanations and good examples.",
            "Too fast for me today, would like more practice time.",
            "Loved the live coding part.",
            "Helpful answers to every question.",
            null,
            "Great lesson, the exercises were fun."
        };
        foreach (var student in students.Take(4))
        {
            foreach (var lesson in reviewable.OrderBy(_ => Rng.Next()).Take(3))
            {
                context.TeacherReviews.Add(new TeacherReview
                {
                    Id = Guid.NewGuid(),
                    TeacherId = lesson.SubstituteTeacherId ?? lesson.MainTeacherId,
                    StudentId = student.Id,
                    LessonId = lesson.Id,
                    Stars = Rng.Next(100) < 75 ? Rng.Next(4, 6) : Rng.Next(2, 4),
                    Comment = comments[Rng.Next(comments.Length)],
                    Created = lesson.Date.ToDateTime(new TimeOnly(20, 0), DateTimeKind.Utc)
                });
            }
        }
    }

    // ------------------------------------------------------------- homework

    private enum HomeworkKind
    {
        /// <summary>Deadline passed long ago; most students were graded, one was rejected, one never submitted.</summary>
        Graded,
        /// <summary>Deadline passed a few days ago; a couple of students submitted (pending), the rest are overdue.</summary>
        Overdue,
        /// <summary>Deadline in a few days; every other student (starting with the first) submitted and waits for grading.</summary>
        OpenWithSubmissions,
        /// <summary>Deadline in about two weeks; nobody has submitted yet.</summary>
        OpenEmpty
    }

    private static async Task SeedHomeworkAsync(ApplicationDbContext context, Group group, Teacher teacher, List<Student> students,
        (string Title, string Comment, HomeworkKind Kind)[] plan)
    {
        var existingTitles = (await context.Homeworks.Where(homework => homework.GroupId == group.Id).Select(homework => homework.Title).ToListAsync()).ToHashSet();
        var now = DateTime.UtcNow;

        foreach (var (title, comment, kind) in plan)
        {
            if (existingTitles.Contains(title))
                continue;

            var deadline = kind switch
            {
                HomeworkKind.Graded => now.AddDays(-12),
                HomeworkKind.Overdue => now.AddDays(-3),
                HomeworkKind.OpenWithSubmissions => now.AddDays(4),
                _ => now.AddDays(13)
            };
            var slug = new string(title.ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : '-').ToArray());
            var homework = new Homework(title, comment, deadline, $"seed/{slug}.pdf", group.Id, teacher.Id, null)
            {
                Created = deadline.AddDays(-7)
            };
            context.Homeworks.Add(homework);

            for (var i = 0; i < students.Count; i++)
            {
                var student = students[i];
                var submittedAt = deadline.AddDays(-Rng.Next(1, 4));
                HomeworkSubmission? submission = kind switch
                {
                    HomeworkKind.Graded when i == students.Count - 1 => null, // never submitted
                    HomeworkKind.Graded => new HomeworkSubmission(homework.Id, student.Id, $"seed/submissions/{slug}-{i + 1}.zip", "Done, see the attached archive."),
                    HomeworkKind.Overdue when i is 1 or 2 => new HomeworkSubmission(homework.Id, student.Id, $"seed/submissions/{slug}-{i + 1}.zip"),
                    HomeworkKind.OpenWithSubmissions when i % 2 == 0 => new HomeworkSubmission(homework.Id, student.Id, $"seed/submissions/{slug}-{i + 1}.zip", "First version, feedback welcome."),
                    _ => null
                };
                if (submission is null)
                    continue;

                submission.Created = kind == HomeworkKind.OpenWithSubmissions ? now.AddDays(-Rng.Next(0, 3)) : submittedAt;
                if (kind == HomeworkKind.Graded)
                {
                    if (i == 2)
                    {
                        submission.Status = SubmissionStatus.Rejected;
                        submission.RejectionReason = "The archive is empty. Please upload your project files.";
                        submission.RejectedAt = deadline.AddDays(2);
                    }
                    else
                    {
                        submission.Status = SubmissionStatus.Graded;
                        submission.Point = Rng.Next(7, 13);
                        submission.TeacherNote = submission.Point >= 10 ? "Excellent work." : "Good, but check the edge cases.";
                        submission.GradedAt = deadline.AddDays(2);
                        submission.GradedByTeacherId = teacher.Id;
                    }
                }
                context.HomeworkSubmissions.Add(submission);
            }
        }
    }

    private static async Task SeedExamsAsync(ApplicationDbContext context, Group defaultGroup, Group groupA, Teacher teacher1, List<Student> defaultStudents)
    {
        const string midterm = "Midterm project: personal portfolio site";
        const string upcoming = "Final exam: algorithms";

        if (!await context.Exams.AnyAsync(exam => exam.Title == midterm))
        {
            var exam = new Exam(midterm, defaultGroup.Id, DateTime.UtcNow.AddDays(-9), teacher1.Id) { Created = DateTime.UtcNow.AddDays(-24) };
            context.Exams.Add(exam);
            for (var i = 0; i < defaultStudents.Count - 2; i++)
            {
                var submission = new ExamSubmission(exam.Id, defaultStudents[i].Id, $"seed/exams/portfolio-{i + 1}.zip", 1)
                {
                    SubmittedAt = exam.Deadline.AddDays(-1),
                    Created = exam.Deadline.AddDays(-1)
                };
                if (i < defaultStudents.Count - 4)
                {
                    submission.Grade = Rng.Next(6, 13);
                    submission.TeacherNote = "Graded against the rubric.";
                    submission.GradedByTeacherId = teacher1.Id;
                    submission.GradedAt = exam.Deadline.AddDays(3);
                }
                context.ExamSubmissions.Add(submission);
            }
        }

        if (!await context.Exams.AnyAsync(exam => exam.Title == upcoming))
            context.Exams.Add(new Exam(upcoming, groupA.Id, DateTime.UtcNow.AddDays(18), teacher1.Id));
    }

    private static async Task SeedStudentCommentsAsync(ApplicationDbContext context, Teacher teacher1, Teacher teacher3,
        List<Student> defaultStudents, List<Student> groupBStudents)
    {
        if (await context.StudentComments.AnyAsync())
            return;

        var notes = new List<(Student? Student, Teacher Teacher, string Content)>
        {
            (defaultStudents.ElementAtOrDefault(0), teacher1, "Very active in class, often helps classmates."),
            (defaultStudents.ElementAtOrDefault(2), teacher1, "Missed two homework deadlines this month. Talked about time management."),
            (groupBStudents.ElementAtOrDefault(1), teacher3, "Strong interest in penetration testing, suggested extra CTF practice.")
        };
        foreach (var (student, teacher, content) in notes)
        {
            if (student is null)
                continue;
            context.StudentComments.Add(new StudentComment
            {
                Id = Guid.NewGuid(),
                StudentId = student.Id,
                TeacherId = teacher.Id,
                Content = content,
                Created = DateTime.UtcNow.AddDays(-Rng.Next(2, 20))
            });
        }
    }

    // ------------------------------------------------------- market, news, quiz

    private static async Task SeedMarketAsync(ApplicationDbContext context, List<Student> defaultStudents)
    {
        var items = new[]
        {
            new MarketItem("LMS Hoodie", "Navy hoodie with the academy logo. Sizes S to XL.", null, 120, 15, true),
            new MarketItem("Sticker pack", "Ten laptop stickers: languages, frameworks and memes.", null, 15, null, true),
            new MarketItem("Coffee mug", "Ceramic mug that says \"It works on my machine\".", null, 40, 25, true),
            new MarketItem("Mechanical keyboard", "Compact 75% keyboard with brown switches.", null, 450, 2, true),
            new MarketItem("Extra mentor session", "30 minutes one-on-one with a mentor of your choice.", null, 80, null, true),
            new MarketItem("Water bottle", "Steel bottle, keeps drinks cold for 24 hours. Back in stock soon.", null, 35, 0, false),
        };

        var existingNames = (await context.MarketItems.Select(item => item.Name).ToListAsync()).ToHashSet();
        var added = items.Where(item => !existingNames.Contains(item.Name)).ToList();
        context.MarketItems.AddRange(added);

        // Orders only on the first run, when the items are new.
        var stickers = added.FirstOrDefault(item => item.Name == "Sticker pack");
        var mug = added.FirstOrDefault(item => item.Name == "Coffee mug");
        var student1 = defaultStudents.FirstOrDefault(student => student.Email == "student1@lms.net");
        var student2 = defaultStudents.FirstOrDefault(student => student.Email == "student2@lms.net");
        if (stickers is not null && student1 is not null)
        {
            context.MarketOrders.Add(new MarketOrder(student1.Id, stickers)
            {
                Status = MarketOrderStatus.Fulfilled,
                ProcessedAt = DateTime.UtcNow.AddDays(-6),
                Created = DateTime.UtcNow.AddDays(-8)
            });
        }
        if (mug is not null && student2 is not null)
        {
            context.MarketOrders.Add(new MarketOrder(student2.Id, mug) { Created = DateTime.UtcNow.AddDays(-1) });
            mug.Stock -= 1;
        }
    }

    private static async Task SeedNewsAsync(ApplicationDbContext context)
    {
        var news = new[]
        {
            new News("Hackathon registration is open",
                "Teams of three to five can register until the end of the month. The theme will be announced on the day.", null, NewsTypes.Public)
                { Created = DateTime.UtcNow.AddDays(-2) },
            new News("Holiday schedule",
                "The academy is closed on public holidays. Lessons that fall on those days are moved to the following Saturday.", null, NewsTypes.Public)
                { Created = DateTime.UtcNow.AddDays(-9) },
            new News("Marketplace now open",
                "Earn coins from lesson marks, homework and exams, and spend them on merch and mentor sessions.", null, NewsTypes.Public)
                { Created = DateTime.UtcNow.AddDays(-15) },
            new News("Grading deadline for the midterm",
                "Please grade all midterm submissions by Friday so students can see their results before the break.", null, NewsTypes.Teacher)
                { Created = DateTime.UtcNow.AddDays(-4) },
        };

        var existingTitles = (await context.News.Select(item => item.Title).ToListAsync()).ToHashSet();
        context.News.AddRange(news.Where(item => !existingTitles.Contains(item.Title)));
    }

    private static async Task SeedQuizAsync(ApplicationDbContext context, Group defaultGroup, Teacher teacher1)
    {
        const string title = "JavaScript basics warm-up";
        if (await context.Quizzes.AnyAsync(quiz => quiz.Title == title))
            return;

        var quiz = new Quiz(title, "JavaScript fundamentals", defaultGroup.Id, teacher1.Id);
        var questions = new (string Text, string[] Options, int Correct)[]
        {
            ("Which keyword declares a variable that cannot be reassigned?", ["var", "let", "const", "static"], 2),
            ("What does typeof null return?", ["\"null\"", "\"object\"", "\"undefined\"", "\"number\""], 1),
            ("Which method adds an item to the end of an array?", ["push", "shift", "unshift", "concat"], 0),
            ("What is the result of 2 + \"2\"?", ["4", "\"22\"", "NaN", "An error"], 1),
        };
        for (var i = 0; i < questions.Length; i++)
        {
            quiz.Questions.Add(new QuizQuestion
            {
                Id = Guid.NewGuid(),
                QuizId = quiz.Id,
                Order = i,
                Text = questions[i].Text,
                Options = questions[i].Options.ToList(),
                CorrectOptionIndex = questions[i].Correct,
                TimeLimitSeconds = 20
            });
        }
        context.Quizzes.Add(quiz);
    }

    // ---------------------------------------------------------------- content

    private static readonly string[] WebDevTopics =
    [
        "HTML document structure", "CSS selectors and the box model", "Flexbox layouts", "CSS Grid", "Responsive design",
        "JavaScript variables and types", "Functions and scope", "Arrays and objects", "DOM manipulation", "Events",
        "Fetch and promises", "Async/await", "Intro to React", "React state and props", "HTTP and REST", "Intro to ASP.NET Core"
    ];

    private static readonly string[] DsaTopics =
    [
        "Big-O notation", "Arrays and dynamic arrays", "Linked lists", "Stacks and queues", "Hash tables", "Recursion",
        "Sorting algorithms", "Binary search", "Trees and traversal", "Heaps", "Graphs: BFS and DFS", "Dynamic programming"
    ];

    private static readonly string[] SecurityTopics =
    [
        "The OSI model", "TCP/IP and ports", "Firewalls", "Network scanning with Nmap", "Common web vulnerabilities",
        "Cryptography basics", "VPNs and tunnelling", "Intrusion detection", "Incident response"
    ];

    private static readonly string[] DesignTopics =
    [
        "Design thinking", "User research", "Personas and journeys", "Wireframing", "Typography", "Colour theory",
        "Prototyping in Figma", "Usability testing", "Design systems"
    ];

    private static readonly (string, string, HomeworkKind)[] WebDevHomework =
    [
        ("Landing page with Flexbox", "Recreate the landing page from the attached mockup using only HTML and Flexbox.", HomeworkKind.Graded),
        ("To-do list in vanilla JS", "Build a to-do list that saves items to localStorage.", HomeworkKind.Overdue),
        ("Weather app with fetch", "Show the current weather for a city using a public API. Handle loading and errors.", HomeworkKind.OpenWithSubmissions),
        ("React counter components", "Build three counter variants and explain how state flows between them.", HomeworkKind.OpenEmpty),
    ];

    private static readonly (string, string, HomeworkKind)[] DsaHomework =
    [
        ("Implement a linked list", "Singly linked list with insert, delete and reverse. Include tests.", HomeworkKind.Graded),
        ("Sorting benchmark", "Compare bubble, merge and quick sort on arrays of 10k, 100k and 1M items.", HomeworkKind.Overdue),
        ("Binary search problems", "Solve the five problems in the attached sheet.", HomeworkKind.OpenWithSubmissions),
        ("Graph traversal", "Implement BFS and DFS and find the shortest path in an unweighted graph.", HomeworkKind.OpenEmpty),
    ];

    private static readonly (string, string, HomeworkKind)[] SecurityHomework =
    [
        ("Subnetting worksheet", "Complete the twenty subnetting exercises.", HomeworkKind.Graded),
        ("Nmap scan report", "Scan the lab network and write up what you found.", HomeworkKind.Overdue),
        ("Firewall rules design", "Design firewall rules for the small office scenario in the brief.", HomeworkKind.OpenWithSubmissions),
    ];

    private static readonly (string, string, HomeworkKind)[] DesignHomework =
    [
        ("User interviews", "Interview three people about how they plan trips and summarise the insights.", HomeworkKind.Graded),
        ("Wireframes for a booking app", "Low-fidelity wireframes for the five core screens.", HomeworkKind.OpenWithSubmissions),
        ("Colour palette study", "Pick a brand and build an accessible palette of eight colours.", HomeworkKind.OpenEmpty),
    ];
}
