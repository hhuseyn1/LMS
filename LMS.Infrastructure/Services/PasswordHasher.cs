using LMS.Application.Interfaces;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;

namespace LMS.Infrastructure.Services;

public class PasswordHasher : IPasswordService
{
    private const byte CurrentVersion = 0x01;

    private const int SaltSize = 128 / 8;     // 16 bytes
    private const int SubkeyLength = 256 / 8; // 32 bytes

    // Legacy (v0) parameters — PBKDF2-HMACSHA1, 1000 iterations.
    private const KeyDerivationPrf LegacyPrf = KeyDerivationPrf.HMACSHA1;
    private const int LegacyIterations = 1000;

    // Current (v1) parameters — PBKDF2-HMACSHA256, OWASP 2023 minimum.
    private const int CurrentIterations = 600_000;

    public string HashPassword(string plainPassword)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] subkey = Rfc2898DeriveBytes.Pbkdf2(
            plainPassword,
            salt,
            CurrentIterations,
            HashAlgorithmName.SHA256,
            SubkeyLength);

        var outputBytes = new byte[1 + SaltSize + SubkeyLength];
        outputBytes[0] = CurrentVersion;
        Buffer.BlockCopy(salt, 0, outputBytes, 1, SaltSize);
        Buffer.BlockCopy(subkey, 0, outputBytes, 1 + SaltSize, SubkeyLength);

        return Convert.ToBase64String(outputBytes);
    }

    public bool VerifyPassword(string hashedPassword, string plainPassword)
    {
        byte[] decoded;
        try
        {
            decoded = Convert.FromBase64String(hashedPassword);
        }
        catch (FormatException)
        {
            return false;
        }

        if (decoded.Length < 1)
            return false;

        return decoded[0] switch
        {
            0x00 => VerifyV0(plainPassword, decoded),
            0x01 => VerifyV1(plainPassword, decoded),
            _ => false
        };
    }

    public bool NeedsRehash(string hashedPassword)
    {
        byte[] decoded;
        try
        {
            decoded = Convert.FromBase64String(hashedPassword);
        }
        catch (FormatException)
        {
            return false;
        }

        return decoded.Length < 1 || decoded[0] != CurrentVersion;
    }

    private static bool VerifyV0(string plainPassword, byte[] decoded)
    {
        if (decoded.Length != 1 + SaltSize + SubkeyLength)
            return false;

        byte[] salt = new byte[SaltSize];
        Buffer.BlockCopy(decoded, 1, salt, 0, salt.Length);

        byte[] expectedSubkey = new byte[SubkeyLength];
        Buffer.BlockCopy(decoded, 1 + salt.Length, expectedSubkey, 0, expectedSubkey.Length);

        byte[] actualSubkey = KeyDerivation.Pbkdf2(plainPassword, salt, LegacyPrf, LegacyIterations, SubkeyLength);
        return CryptographicOperations.FixedTimeEquals(actualSubkey, expectedSubkey);
    }

    private static bool VerifyV1(string plainPassword, byte[] decoded)
    {
        if (decoded.Length != 1 + SaltSize + SubkeyLength)
            return false;

        byte[] salt = new byte[SaltSize];
        Buffer.BlockCopy(decoded, 1, salt, 0, salt.Length);

        byte[] expectedSubkey = new byte[SubkeyLength];
        Buffer.BlockCopy(decoded, 1 + salt.Length, expectedSubkey, 0, expectedSubkey.Length);

        byte[] actualSubkey = Rfc2898DeriveBytes.Pbkdf2(plainPassword, salt, CurrentIterations, HashAlgorithmName.SHA256, SubkeyLength);
        return CryptographicOperations.FixedTimeEquals(actualSubkey, expectedSubkey);
    }
}
