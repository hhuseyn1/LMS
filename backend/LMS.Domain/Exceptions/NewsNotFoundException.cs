namespace LMS.Domain.Exceptions;
public class NewsNotFoundException : NotFoundException
{
    public NewsNotFoundException()
        : base("News not found.")
    { }

    public NewsNotFoundException(Guid newsId)
        : base($"News '{newsId}' not found.")
    { }
}
