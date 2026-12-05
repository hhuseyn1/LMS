using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface INewsService
{
    Task<Page<NewsModel>> GetNewsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false, NewsTypes? type = null);
    Task<NewsModel> GetNewsByIdAsync(Guid newsId, Roles? userRole = null);
    Task<Page<NewsModel>> GetNewsByTypeAsync(NewsTypes type, int skip = 0, int take = 15, string? orderBy = null, bool isDescending = false);
    Task CreateNewsAsync(CreateNewsRequest request);
    Task UpdateNewsAsync(Guid newsId, UpdateNewsRequest request);
    Task DeleteNewsAsync(Guid newsId);
    Task<string> UploadBannerAsync(Stream content, string fileName);
}
