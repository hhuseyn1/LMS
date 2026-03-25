namespace LMS.Domain.Interfaces;

public interface ITokenProvider
{
    Task<string?> GetAccessTokenAsync();
}