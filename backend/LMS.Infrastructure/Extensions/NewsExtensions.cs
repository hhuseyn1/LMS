using LMS.Application.Helpers;
using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class NewsExtensions
{
    public static NewsModel MapToModel(this News news) => new()
    {
        Id = news.Id,
        Title = news.Title,
        Type = news.Type,
        Description = news.Description,
        Banner = news.Banner,
        Created = BakuTimeConverter.ToBaku(news.Created),
    };
}
