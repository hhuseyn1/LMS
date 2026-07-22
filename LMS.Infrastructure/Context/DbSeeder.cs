using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Context;

public static class DbSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, IPasswordService passwordService)
    {
        if (await context.Admins.AnyAsync())
            return;

        // Admin
        var adminPassword = passwordService.HashPassword("admin");
        var admin = new Admin("Admin", "User", "admin@lms.net", adminPassword);
        context.Admins.Add(admin);

        // Teachers
        var teacherPassword = passwordService.HashPassword("teacher");
        var teacher1 = new Teacher("Teacher", "One", "teacher1@lms.net", teacherPassword);
        var teacher2 = new Teacher("Teacher", "Two", "teacher2@lms.net", teacherPassword);
        context.Teachers.AddRange(teacher1, teacher2);

        // Faculties
        var facultySoftwareDev = new Faculty("Software Development") { BasePrice = 1200m };
        var facultyCyberSecurity = new Faculty("Cybersecurity") { BasePrice = 1300m };
        var facultyDesign = new Faculty("Design") { BasePrice = 1000m };
        context.Faculties.AddRange(facultySoftwareDev, facultyCyberSecurity, facultyDesign);

        // Courses
        var courseWebDev = new Course("Full-Stack Web Development") { Description = "HTML, CSS, JavaScript and backend fundamentals" };
        var courseDsa = new Course("Data Structures & Algorithms") { Description = "Core CS fundamentals and problem solving" };
        var courseNetworkSecurity = new Course("Network Security Fundamentals") { Description = "Network defense, threats and mitigation" };
        var courseUiUx = new Course("UI/UX Design") { Description = "User research, wireframing and prototyping" };
        context.Courses.AddRange(courseWebDev, courseDsa, courseNetworkSecurity, courseUiUx);

        // Tracks
        var trackSoftwareEngineering = new Track("Software Engineering Track") { Description = "Web development through data structures & algorithms" };
        var trackCyberSecurity = new Track("Cybersecurity Track") { Description = "Network security specialization" };
        var trackDesign = new Track("Design Track") { Description = "UI/UX design specialization" };
        context.Tracks.AddRange(trackSoftwareEngineering, trackCyberSecurity, trackDesign);

        context.TrackCourses.AddRange(
            new TrackCourse { Id = Guid.NewGuid(), TrackId = trackSoftwareEngineering.Id, CourseId = courseWebDev.Id, Order = 1, Created = DateTime.UtcNow },
            new TrackCourse { Id = Guid.NewGuid(), TrackId = trackSoftwareEngineering.Id, CourseId = courseDsa.Id, Order = 2, Created = DateTime.UtcNow },
            new TrackCourse { Id = Guid.NewGuid(), TrackId = trackCyberSecurity.Id, CourseId = courseNetworkSecurity.Id, Order = 1, Created = DateTime.UtcNow },
            new TrackCourse { Id = Guid.NewGuid(), TrackId = trackDesign.Id, CourseId = courseUiUx.Id, Order = 1, Created = DateTime.UtcNow }
        );

        // Groups
        var defaultGroup = new Group("Default") { IsDefault = true, MaxStudent = 30, FacultyId = facultySoftwareDev.Id, CourseId = courseWebDev.Id };
        var groupA = new Group("Group A") { FacultyId = facultySoftwareDev.Id, CourseId = courseDsa.Id };
        var groupB = new Group("Group B") { FacultyId = facultyCyberSecurity.Id, CourseId = courseNetworkSecurity.Id };
        var groupC = new Group("Group C") { FacultyId = facultyDesign.Id, CourseId = courseUiUx.Id };
        context.Groups.AddRange(defaultGroup, groupA, groupB, groupC);

        // Students
        var studentPassword = passwordService.HashPassword("student");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var defaultGroupStudents = new List<Student>();

        for (var i = 1; i <= 9; i++)
        {
            var student = new Student("Student", $"Student{i:D2}", $"student{i}@lms.net", studentPassword)
            {
                GroupId = defaultGroup.Id
            };
            context.Students.Add(student);
            defaultGroupStudents.Add(student);

            var schedule = new PaymentSchedule
            {
                Id = Guid.NewGuid(),
                StudentId = student.Id,
                Description = "Default payment plan",
                CreatedById = admin.Id,
                Created = DateTime.UtcNow,
                Installments = Enumerable.Range(1, 6).Select(month => new PaymentInstallment
                {
                    Id = Guid.NewGuid(),
                    DueDate = today.AddMonths(month),
                    Amount = 100m,
                    Label = $"Month {month}",
                    Created = DateTime.UtcNow
                }).ToList()
            };
            context.PaymentSchedules.Add(schedule);
        }

        // Rooms
        var room1 = new Room("Room 101");
        var room2 = new Room("Room 102");
        var room3 = new Room("Room 103");
        context.Rooms.AddRange(room1, room2, room3);

        // Managers
        var managerPassword = passwordService.HashPassword("manager");
        var manager1 = new Manager("Manager", "One", "manager1@lms.net", managerPassword);
        var manager2 = new Manager("Manager", "Two", "manager2@lms.net", managerPassword);
        context.Managers.AddRange(manager1, manager2);

        // Payment plan types
        context.PaymentPlanTypes.AddRange(
            new PaymentPlanType { Id = Guid.NewGuid(), Name = "Monthly", IntervalMonths = 1, TotalDurationMonths = 6, DiscountPercentage = 0m, Description = "Pay every month", Created = DateTime.UtcNow },
            new PaymentPlanType { Id = Guid.NewGuid(), Name = "Quarterly", IntervalMonths = 3, TotalDurationMonths = 6, DiscountPercentage = 5m, Description = "Pay every 3 months, 5% discount", Created = DateTime.UtcNow },
            new PaymentPlanType { Id = Guid.NewGuid(), Name = "Full Payment", IntervalMonths = 6, TotalDurationMonths = 6, DiscountPercentage = 10m, Description = "Pay upfront, 10% discount", Created = DateTime.UtcNow }
        );

        // News
        context.News.AddRange(
            new News("Welcome to LMS!", "We're excited to launch our new learning platform for students and teachers.", null, NewsTypes.Public),
            new News("New Semester Schedule Published", "Check your group's updated lesson schedule in the Timetable section.", null, NewsTypes.Public),
            new News("Reminder: Submit Homework On Time", "Late submissions may affect your grade. Please check upcoming deadlines.", null, NewsTypes.Teacher)
        );

        // Homeworks
        context.Homeworks.AddRange(
            new Homework("Introduction Assignment", "Complete the exercises in chapter 1", DateTime.UtcNow.AddDays(7), "seed/homework-intro.pdf", defaultGroup.Id, teacher1.Id, null),
            new Homework("Data Analysis Basics", "Analyze the provided dataset and summarize your findings", DateTime.UtcNow.AddDays(10), "seed/homework-data-basics.pdf", groupA.Id, teacher2.Id, null)
        );

        // Track enrollments (default group students on the Software Engineering track)
        context.StudentTrackEnrollments.AddRange(defaultGroupStudents.Select(student => new StudentTrackEnrollment
        {
            Id = Guid.NewGuid(),
            StudentId = student.Id,
            TrackId = trackSoftwareEngineering.Id,
            EnrolledAt = DateTime.UtcNow,
            Created = DateTime.UtcNow
        }));

        await context.SaveChangesAsync();
    }
}
