using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Reflection;

namespace LMS.Infrastructure.Extensions;

public static class QueryFields
{
    public static readonly IReadOnlySet<string> Person = Create("Name", "Surname", "Patronymic", "Email", "PhoneNumber", "Created");
    public static readonly IReadOnlySet<string> Group = Create("Name", "Created");
    public static readonly IReadOnlySet<string> News = Create("Title", "Created", "Type");

    private static HashSet<string> Create(params string[] fields) => new(fields, StringComparer.OrdinalIgnoreCase);
}

public static class QueryableExtensions
{
    private static readonly MethodInfo IlikeMethod = typeof(NpgsqlDbFunctionsExtensions)
        .GetMethod(
            nameof(NpgsqlDbFunctionsExtensions.ILike),
            BindingFlags.Public | BindingFlags.Static,
            [typeof(DbFunctions), typeof(string), typeof(string)])!;

    public static IQueryable<T> ApplyILikeFilter<T>(this IQueryable<T> query, string? by, string? value, IReadOnlySet<string> allowed)
    {
        if (string.IsNullOrWhiteSpace(by) || string.IsNullOrWhiteSpace(value))
            return query;

        var property = FindAllowedProperty<T>(by, allowed);

        if (property is null || property.PropertyType != typeof(string))
            return query;

        var parameter = Expression.Parameter(typeof(T), "entity");
        var memberExpression = Expression.Property(parameter, property);
        var pattern = Expression.Constant($"%{EscapeLikePattern(value)}%");

        var ilikeCall = Expression.Call(
            null,
            IlikeMethod,
            Expression.Constant(EF.Functions),
            memberExpression,
            pattern);

        var lambda = Expression.Lambda<Func<T, bool>>(ilikeCall, parameter);

        return query.Where(lambda);
    }

    public static IQueryable<T> ApplyOrderBy<T>(this IQueryable<T> query, string? orderBy, bool desc, IReadOnlySet<string> allowed)
    {
        if (string.IsNullOrWhiteSpace(orderBy))
            return query;

        var property = FindAllowedProperty<T>(orderBy, allowed);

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

    public static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static PropertyInfo? FindAllowedProperty<T>(string name, IReadOnlySet<string> allowed) =>
        allowed.Contains(name)
            ? typeof(T).GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
            : null;
}
