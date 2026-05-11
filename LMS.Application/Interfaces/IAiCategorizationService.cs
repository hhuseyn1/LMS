using LMS.Domain.Enums;

namespace LMS.Application.Interfaces;

public interface IAiCategorizationService
{
    Task<SupportCategory> CategorizeAsync(string title, string message);
}
