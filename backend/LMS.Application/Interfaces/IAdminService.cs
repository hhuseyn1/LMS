using LMS.Domain.Models;

namespace LMS.Application.Interfaces;

public interface IAdminService
{
    Task<AdminDashboardStatsModel> GetDashboardStatsAsync(int months = 6);
}
