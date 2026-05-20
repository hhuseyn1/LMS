using LMS.Application.Interfaces;
using LMS.Domain.Entities;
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

        // Groups
        var defaultGroup = new Group("Default") { IsDefault = true, MaxStudent = 30 };
        var groupA = new Group("Group A");
        var groupB = new Group("Group B");
        var groupC = new Group("Group C");
        context.Groups.AddRange(defaultGroup, groupA, groupB, groupC);

        // Students
        var studentPassword = passwordService.HashPassword("student");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        for (var i = 1; i <= 9; i++)
        {
            var student = new Student("Student", $"Student{i:D2}", $"student{i}@lms.net", studentPassword)
            {
                GroupId = defaultGroup.Id
            };
            context.Students.Add(student);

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

        await context.SaveChangesAsync();
    }
}
