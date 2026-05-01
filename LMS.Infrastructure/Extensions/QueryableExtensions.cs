using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Reflection;

namespace LMS.Infrastructure.Extensions;

public static class QueryableExtensions
{
    private static readonly MethodInfo IlikeMethod = typeof(NpgsqlDbFunctionsExtensions)
        .GetMethod(
            nameof(NpgsqlDbFunctionsExtensions.ILike),
            BindingFlags.Public | BindingFlags.Static,
            [typeof(DbFunctions), typeof(string), typeof(string)])!;

    public static IQueryable<T> ApplyILikeFilter<T>(this IQueryable<T> query, string? by, string? value)
    {
        if (string.IsNullOrWhiteSpace(by) || string.IsNullOrWhiteSpace(value))
            return query;

        var property = typeof(T).GetProperty(by, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

        if (property is null || property.PropertyType != typeof(string))
            return query;

        var parameter = Expression.Parameter(typeof(T), "entity");
        var memberExpression = Expression.Property(parameter, property);
        var pattern = Expression.Constant($"%{value}%");

        var ilikeCall = Expression.Call(
            null,
            IlikeMethod,
            Expression.Constant(EF.Functions),
            memberExpression,
            pattern);

        var lambda = Expression.Lambda<Func<T, bool>>(ilikeCall, parameter);

        return query.Where(lambda);
    }

    public static IQueryable<T> ApplyOrderBy<T>(this IQueryable<T> query, string? orderBy, bool desc)
    {
        if (string.IsNullOrWhiteSpace(orderBy))
            return query;

        var property = typeof(T).GetProperty(orderBy, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

        if (property is null)
            return query;

        var parameter = Expression.Parameter(typeof(T), "entity");
        var memberExpression = Expression.Property(parameter, property);
        var converted = Expression.Convert(memberExpression, typeof(object));
        var lambda = Expression.Lambda<Func<T, object>>(converted, parameter);

        return desc
            ? query.OrderByDescending(lambda)
            : query.OrderBy(lambda);
    }
}
