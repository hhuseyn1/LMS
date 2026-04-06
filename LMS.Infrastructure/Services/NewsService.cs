using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Reflection;

namespace LMS.Infrastructure.Services;

public class NewsService(ApplicationDbContext context) : INewsService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<Page<NewsModel>> GetNewsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, 30);

        if (take == 0)
            return new Page<NewsModel>();

        var query = _context.News.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filterBy))
        {
            ParameterExpression parameter = Expression.Parameter(typeof(News), "news");
            MemberExpression? memberExpression = null;

            if (typeof(News).GetProperty(filterBy) is not null)
                memberExpression = Expression.Property(parameter, filterBy);

            if (memberExpression is not null)
            {
                MethodInfo likeMethod = typeof(DbFunctionsExtensions)
                    .GetMethod(nameof(DbFunctionsExtensions.Like),
                    BindingFlags.Public | BindingFlags.Static,
                    [typeof(DbFunctions), typeof(string), typeof(string)])!;

                MethodCallExpression likeMethodExpression = Expression.Call(null, likeMethod, Expression.Constant(EF.Functions), memberExpression, Expression.Constant($"%{filterValue}%"));
                var expr = Expression.Lambda<Func<News, bool>>(likeMethodExpression, parameter);

                query = query.Where(expr);
            }
        }

        var count = await query.CountAsync();

        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            ParameterExpression parameter = Expression.Parameter(typeof(News), "news");
            MemberExpression? memberExpression = null;

            if (typeof(News).GetProperty(orderBy) is not null)
                memberExpression = Expression.Property(parameter, orderBy);

            if (memberExpression is not null)
            {
                Expression convertedMemberExpression = Expression.Convert(memberExpression, typeof(object));
                var expr = Expression.Lambda<Func<News, object>>(convertedMemberExpression, parameter);

                query = isDescending ? query.OrderByDescending(expr) : query.OrderBy(expr);
            }
        }

        var items = await query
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

        if (userRole is Roles.Admin or Roles.Manager or Roles.Teacher)
            return news;

        if (userRole is Roles.Student && news.Type == NewsTypes.Public)
            return news;

        throw new NewsNotFoundException(newsId);
    }

    public async Task<Page<NewsModel>> GetNewsByTypeAsync(NewsTypes type, int skip = 0, int take = 15, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, 30);

        if (take == 0)
            return new Page<NewsModel>();

        var query = _context.News
            .AsNoTracking()
            .Where(news => news.Type == type);

        var count = await query.CountAsync();

        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            ParameterExpression parameter = Expression.Parameter(typeof(News), "news");
            MemberExpression? memberExpression = null;

            if (typeof(News).GetProperty(orderBy) != null)
                memberExpression = Expression.Property(parameter, orderBy);

            if (memberExpression != null)
            {
                Expression converted = Expression.Convert(memberExpression, typeof(object));
                var lambda = Expression.Lambda<Func<News, object>>(converted, parameter);
                query = isDescending ? query.OrderByDescending(lambda) : query.OrderBy(lambda);
            }
        }

        var items = await query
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
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ParameterValidationException(nameof(request.Title));

        if (string.IsNullOrWhiteSpace(request.Description))
            throw new ParameterValidationException(nameof(request.Description));

        if (string.IsNullOrWhiteSpace(request.Banner))
            throw new ParameterValidationException(nameof(request.Banner));

        if (!request.Type.HasValue)
            throw new ParameterValidationException(nameof(request.Type));

        var news = new News(request.Title, request.Description, request.Banner, request.Type.Value);

        _context.News.Add(news);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateNewsAsync(Guid newsId, UpdateNewsRequest request)
    {
        var news = await _context.News.AsNoTracking().FirstOrDefaultAsync(news => news.Id == newsId) 
            ?? throw new NewsNotFoundException(newsId);

        if (!string.IsNullOrWhiteSpace(request.Title))
            news.Title = request.Title;

        if (!string.IsNullOrWhiteSpace(request.Description))
            news.Description = request.Description;

        if (!string.IsNullOrWhiteSpace(request.Banner))
            news.Banner = request.Banner;

        if (request.Type.HasValue)
            news.Type = request.Type.Value;

        _context.News.Update(news);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteNewsAsync(Guid newsId)
    {
        var news = await _context.News.AsNoTracking().FirstOrDefaultAsync(news => news.Id == newsId) 
            ?? throw new NewsNotFoundException(newsId);

        _context.News.Remove(news);
        await _context.SaveChangesAsync();
    }
}