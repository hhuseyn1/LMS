namespace LMS.Domain.Exceptions;
public class NewsNotFoundException : Exception
{
    public NewsNotFoundException()
        : base("News not found.")
    { }

    public NewsNotFoundException(Guid newsId)
        : base($"News '{newsId}' not found.")
    {}
}