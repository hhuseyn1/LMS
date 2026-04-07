using LMS.Application.Interfaces;

namespace LMS.Infrastructure.Services;

public class PasswordService : IPasswordService
{
    public string HashPassword(string plainPassword)
        => PasswordHasher.HashPassword(plainPassword);

    public bool VerifyPassword(string hashedPassword, string plainPassword)
        => PasswordHasher.VerifyHashedPassword(hashedPassword, plainPassword);
}
