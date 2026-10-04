using LMS.Application.Validators.User;
using LMS.Domain.Models.Requests;

namespace LMS.Tests;

public class PasswordRulesTests
{
    private static bool Valid(string password) =>
        new ResetPasswordRequestValidator().Validate(new ResetPasswordRequest { NewPassword = password }).IsValid;

    [Theory]
    [InlineData("Passw0rd12345")]
    [InlineData("1234567890a")]
    [InlineData("пароль12345")]
    public void StrongPasswords_AreAccepted(string password) => Assert.True(Valid(password));

    [Theory]
    [InlineData("")]
    [InlineData("short1")]
    [InlineData("onlylettersonly")]
    [InlineData("12345678901234")]
    public void WeakPasswords_AreRejected(string password) => Assert.False(Valid(password));

    [Fact]
    public void OverlongPasswords_AreRejected() => Assert.False(Valid(new string('a', 128) + "1"));
}
