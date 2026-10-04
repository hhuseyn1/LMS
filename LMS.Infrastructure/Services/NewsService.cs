using LMS.Application.Constants;
using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Application.Services;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class NewsService(
    ApplicationDbContext context,
    IFileStorageService fileStorage) : INewsService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IFileStorageService _fileStorage = fileStorage;

    public async Task<Page<NewsModel>> GetNewsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false, NewsTypes? type = null)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<NewsModel>();

        var query = _context.News
            .AsNoTracking()
            .ApplyILikeFilter(filterBy, filterValue, QueryFields.News);

        if (type.HasValue)
            query = query.Where(news => news.Type == type.Value);

        var count = await query.CountAsync();

        var items = await query
            .ApplyOrderBy(orderBy, isDescending, QueryFields.News)
            .Skip(skip)
            .Take(take)
            .Select(news => news.MapToModel())
            .ToArrayAsync();

        return new Page<NewsModel>
        {
            Count = count,
            Items = items
        };
    }

    public async Task<NewsModel> GetNewsByIdAsync(Guid newsId, Roles? userRole = null)
    {
        var news = await _context.News
            .AsNoTracking()
            .Where(news => news.Id == newsId)
            .Select(news => news.MapToModel())
            .FirstOrDefaultAsync()
            ?? throw new NewsNotFoundException(newsId);

        if (userRole is null)
            throw new NewsNotFoundException(newsId);

        if (userRole is Roles.Admin or Roles.Manager or Roles.Teacher)
            return news;

        if (userRole is Roles.Student && news.Type == NewsTypes.Public)
            return news;

        throw new NewsNotFoundException(newsId);
    }

    public async Task<Page<NewsModel>> GetNewsByTypeAsync(NewsTypes type, int skip = 0, int take = 15, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<NewsModel>();

        var query = _context.News
            .AsNoTracking()
            .Where(news => news.Type == type);

        var count = await query.CountAsync();

        var items = await query
            .ApplyOrderBy(orderBy, isDescending, QueryFields.News)
            .Skip(skip)
            .Take(take)
            .Select(news => news.MapToModel())
            .ToArrayAsync();

        return new Page<NewsModel>
        {
            Count = count,
            Items = items
        };
    }

    public async Task CreateNewsAsync(CreateNewsRequest request)
    {
        var banner = string.IsNullOrWhiteSpace(request.Banner)
            ? AppConstants.DefaultNewsBannerPath
            : request.Banner;

        var news = new News(request.Title!, request.Description!, banner, request.Type!.Value);

        _context.News.Add(news);
        await _context.SaveChangesAsync();
    }

    public async Task<string> UploadBannerAsync(Stream content, string fileName)
    {
        var validated = await ImageUploadHelper.ValidateAsync(content, fileName);

        return await _fileStorage.SaveAsync(validated, "news-banners", fileName);
    }

    public async Task UpdateNewsAsync(Guid newsId, UpdateNewsRequest request)
    {
        var news = await _context.News.FirstOrDefaultAsync(news => news.Id == newsId)
            ?? throw new NewsNotFoundException(newsId);

        if (!string.IsNullOrWhiteSpace(request.Title))
            news.Title = request.Title;

        if (!string.IsNullOrWhiteSpace(request.Description))
            news.Description = request.Description;

        if (!string.IsNullOrWhiteSpace(request.Banner))
            news.Banner = request.Banner;

        if (request.Type.HasValue)
            news.Type = request.Type.Value;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteNewsAsync(Guid newsId)
    {
        var deleted = await _context.News
            .Where(news => news.Id == newsId)
            .ExecuteDeleteAsync();

        if (deleted == 0)
            throw new NewsNotFoundException(newsId);
    }
}
