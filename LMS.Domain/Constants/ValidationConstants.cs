namespace LMS.Domain.Constants;

public static class ValidationConstants
{
    /// <summary>
    /// Azerbaijani mobile number in the format +994XX123-12-12,
    /// where XX is one of the valid operator codes (10/50/55/60/70/77/99).
    /// </summary>
    public const string AzerbaijaniMobilePhone = @"^\+994(10|50|55|60|70|77|99)\d{3}-\d{2}-\d{2}$";

    public const string AzerbaijaniMobilePhoneMessage =
        "Phone number must be a valid Azerbaijani mobile number, e.g. +994501234567 in the format +994XX123-12-12.";
}
