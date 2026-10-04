using LMS.Infrastructure.Extensions;

namespace LMS.Tests;

public class QueryableExtensionsTests
{
    private sealed class Person
    {
        public string Name { get; set; } = "";
        public string Password { get; set; } = "";
    }

    private static readonly IQueryable<Person> Source = new List<Person>().AsQueryable();

    [Theory]
    [InlineData("Password")]
    [InlineData("password")]
    [InlineData("Missing")]
    public void Filter_IgnoresPropertiesOutsideTheAllowList(string field)
    {
        var result = Source.ApplyILikeFilter(field, "a", QueryFields.Person);

        Assert.Same(Source.Expression, result.Expression);
    }

    [Theory]
    [InlineData("Password")]
    [InlineData("password")]
    public void OrderBy_IgnoresPropertiesOutsideTheAllowList(string field)
    {
        var result = Source.ApplyOrderBy(field, false, QueryFields.Person);

        Assert.Same(Source.Expression, result.Expression);
    }

    [Fact]
    public void Filter_AndOrderBy_AcceptAllowedProperties()
    {
        Assert.NotSame(Source.Expression, Source.ApplyILikeFilter("name", "a", QueryFields.Person).Expression);
        Assert.NotSame(Source.Expression, Source.ApplyOrderBy("Name", true, QueryFields.Person).Expression);
    }

    [Fact]
    public void EscapeLikePattern_NeutralisesWildcards()
    {
        Assert.Equal(@"100\%\_a\\b", QueryableExtensions.EscapeLikePattern(@"100%_a\b"));
    }
}
