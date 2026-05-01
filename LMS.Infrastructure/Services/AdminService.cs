using LMS.Application.Interfaces;
using LMS.Application.Settings;
using LMS.Domain.Entities;
using LMS.Domain.Models;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LMS.Infrastructure.Services;

public class AdminService(
    ApplicationDbContext context,
    IOptionsSnapshot<DashboardSettings> dashboardOptions) : IAdminService
{
    private readonly ApplicationDbContext _context = context;
    private readonly DashboardSettings _dashboard = dashboardOptions.Value;

    public async Task<AdminDashboardStatsModel> GetDashboardStatsAsync(int months = 6)
    {
        if (months <= 0)
            months = _dashboard.DefaultMonths;

        if (months > _dashboard.MaxMonths)
            months = _dashboard.MaxMonths;

        var now = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
        var fromDate = new DateTime(
            now.Year,
            now.Month,
            1, 0, 0, 0,
            DateTimeKind.Utc
        ).AddMonths(-(months - 1));

        var totalStudents = await _context.Students.CountAsync();
        var totalTeachers = await _context.Teachers.CountAsync();
        var totalManagers = await _context.Managers.CountAsync();
        var totalGroups = await _context.Groups.CountAsync();

        var studentsByMonth = await GroupByMonthAsync(_context.Students, fromDate);
        var teachersByMonth = await GroupByMonthAsync(_context.Teachers, fromDate);
        var managersByMonth = await GroupByMonthAsync(_context.Managers, fromDate);
        var groupsByMonth = await GroupByMonthAsync(_context.Groups, fromDate);

        var monthly = new List<MonthlyDashboardStatsModel>();

        for (int i = 0; i < months; i++)
        {
            var date = fromDate.AddMonths(i);
            var year = date.Year;
            var month = date.Month;

            monthly.Add(new MonthlyDashboardStatsModel
            {
                Year = year,
                Month = month,
                NewStudents = studentsByMonth.FirstOrDefault(stats => stats.Year == year && stats.Month == month).Count,
                NewTeachers = teachersByMonth.FirstOrDefault(stats => stats.Year == year && stats.Month == month).Count,
                NewManagers = managersByMonth.FirstOrDefault(stats => stats.Year == year && stats.Month == month).Count,
                NewGroups = groupsByMonth.FirstOrDefault(stats => stats.Year == year && stats.Month == month).Count
            });
        }

        return new AdminDashboardStatsModel
        {
            TotalStudents = totalStudents,
            TotalTeachers = totalTeachers,
            TotalManagers = totalManagers,
            TotalGroups = totalGroups,
            Monthly = monthly
        };
    }

    private static async Task<List<(int Year, int Month, int Count)>> GroupByMonthAsync<T>(
        IQueryable<T> query,
        DateTime fromDate) where T : BaseEntity
    {
        return await query
            .Where(entity => entity.Created >= fromDate)
            .GroupBy(entity => new { entity.Created.Year, entity.Created.Month })
            .Select(grouping => new ValueTuple<int, int, int>(
                grouping.Key.Year,
                grouping.Key.Month,
                grouping.Count()))
            .ToListAsync();
    }
}