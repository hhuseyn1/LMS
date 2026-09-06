namespace LMS.Admin.Services;

public static class CredentialGenerator
{

    public static string? GenerateEmail(string? name, string? surname, string? patronymic)
    {
        static string Clean(string? s) =>
            (s ?? "").ToLowerInvariant().Trim()
            .Replace("ə", "e").Replace("ü", "u").Replace("ö", "o")
            .Replace("ğ", "g").Replace("ı", "i").Replace("ş", "s").Replace("ç", "c")
            .Replace(" ", "");

        var parts = new[] { Clean(name), Clean(surname), Clean(patronymic) }
            .Where(p => !string.IsNullOrEmpty(p))
            .ToArray();

        return parts.Length == 0 ? null : string.Join(".", parts) + "@lms.edu";
    }

    public static string GeneratePassword()
    {
        const string lower = "abcdefghijkmnpqrstuvwxyz";
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string digits = "23456789";
        const string special = "!@#$%";
        var all = lower + upper + digits + special;
        var rng = new Random();
        var chars = new char[10];
        chars[0] = upper[rng.Next(upper.Length)];
        chars[1] = digits[rng.Next(digits.Length)];
        chars[2] = special[rng.Next(special.Length)];
        for (int i = 3; i < chars.Length; i++)
            chars[i] = all[rng.Next(all.Length)];
        return new string(chars.OrderBy(_ => rng.Next()).ToArray());
    }
}
