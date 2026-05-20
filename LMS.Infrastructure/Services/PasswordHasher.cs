using LMS.Application.Interfaces;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;

namespace LMS.Infrastructure.Services;

public class PasswordHasher : IPasswordService
{
    public string HashPassword(string plainPassword)
    {
        const KeyDerivationPrf pbkdf2Prf = KeyDerivationPrf.HMACSHA1;
        const int pbkdf2IterCount = 1000;
        const int pbkdf2SubkeyLength = 256 / 8;
        const int saltSize = 128 / 8;

        byte[] salt = new byte[saltSize];
        RandomNumberGenerator.Fill(salt);
        byte[] subkey = KeyDerivation.Pbkdf2(plainPassword, salt, pbkdf2Prf, pbkdf2IterCount, pbkdf2SubkeyLength);

        var outputBytes = new byte[1 + saltSize + pbkdf2SubkeyLength];
        outputBytes[0] = 0x00;
        Buffer.BlockCopy(salt, 0, outputBytes, 1, saltSize);
        Buffer.BlockCopy(subkey, 0, outputBytes, 1 + saltSize, pbkdf2SubkeyLength);

        return Convert.ToBase64String(outputBytes);
    }

    public bool VerifyPassword(string hashedPassword, string plainPassword)
    {
        var hashedPasswordBytes = Convert.FromBase64String(hashedPassword);
        const KeyDerivationPrf pbkdf2Prf = KeyDerivationPrf.HMACSHA1;
        const int pbkdf2IterCount = 1000;
        const int pbkdf2SubkeyLength = 256 / 8;
        const int saltSize = 128 / 8;

        if (hashedPasswordBytes.Length != 1 + saltSize + pbkdf2SubkeyLength)
            return false;

        byte[] salt = new byte[saltSize];
        Buffer.BlockCopy(hashedPasswordBytes, 1, salt, 0, salt.Length);

        byte[] expectedSubkey = new byte[pbkdf2SubkeyLength];
        Buffer.BlockCopy(hashedPasswordBytes, 1 + salt.Length, expectedSubkey, 0, expectedSubkey.Length);

        byte[] actualSubkey = KeyDerivation.Pbkdf2(plainPassword, salt, pbkdf2Prf, pbkdf2IterCount, pbkdf2SubkeyLength);
        return CryptographicOperations.FixedTimeEquals(actualSubkey, expectedSubkey);
    }
}