namespace LMS.Application.Interfaces;

public interface IPasswordService
{
    string HashPassword(string plainPassword);
    bool VerifyPassword(string hashedPassword, string plainPassword);
    bool NeedsRehash(string hashedPassword);
}
