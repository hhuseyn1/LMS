namespace LMS.Application.Interfaces;

public interface ISessionValidator
{
    /// <summary>Whether the session still exists. Answers come from the distributed cache, then the database.</summary>
    Task<bool> IsActiveAsync(Guid sessionId);
}
