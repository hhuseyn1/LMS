using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Context;

public static class DbSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, IPasswordService passwordService)
    {
        if (await context.AllUsers.AnyAsync())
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

        // Rooms
        var room1 = new Room("Room 101");
        var room2 = new Room("Room 102");
        var room3 = new Room("Room 103");
        context.Rooms.AddRange(room1, room2, room3);

        // Groups — EF Core assigns Guid values during Add, so IDs are usable before SaveChanges
        var group1 = new Group("Group A");
        var group2 = new Group("Group B");
        var group3 = new Group("Group C");
        context.Groups.AddRange(group1, group2, group3);

        // Students
        var groups = new[] { group1, group2, group3 };
        var studentPassword = passwordService.HashPassword("student");

        for (var i = 1; i <= 9; i++)
        {
            var assignedGroup = groups[(i - 1) / 3];
            var student = new Student("Student", $"Student{i:D2}", $"student{i}@lms.net", studentPassword)
            {
                GroupId = assignedGroup.Id
            };
            context.Students.Add(student);
        }

        await context.SaveChangesAsync();
    }
}
