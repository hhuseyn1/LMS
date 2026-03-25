using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IManagerService
{
    Task<Page<ManagerModel>> GetManagersAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false);
    Task<ManagerModel> GetManagerByIdAsync(Guid managerId);
    Task CreateManagerAsync(CreateManagerRequest request);
    Task UpdateManagerAsync(Guid managerId, UpdateManagerRequest request);
    Task DeleteManagerAsync(Guid managerId);
}
