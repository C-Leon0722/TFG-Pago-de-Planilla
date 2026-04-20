using Aplicacion.Services;
using FluentAssertions;
using Xunit;

namespace Aplicacion.Tests;

public class ValidationServiceTests
{
    #region Email

    [Theory]
    [InlineData("user@example.com", true)]
    [InlineData("user.name@domain.co.cr", true)]
    [InlineData("", false)]
    [InlineData("not-an-email", false)]
    [InlineData("@domain.com", false)]
    [InlineData("user@", false)]
    [InlineData("user@.com", false)]
    public void IsValidEmail_ShouldReturnExpected(string email, bool expected)
    {
        ValidationService.IsValidEmail(email).Should().Be(expected);
    }

    #endregion

    #region Password

    [Theory]
    [InlineData("Abc123!@", true)]
    [InlineData("StrongP@ss1", true)]
    [InlineData("short1!", false)]       // < 8 chars
    [InlineData("alllowercase1!", false)] // no uppercase (actually has none)
    [InlineData("ALLUPPERCASE1!", false)] // no lowercase (actually has none - wait this has no lower)
    [InlineData("NoDigits!@Ab", false)]
    [InlineData("NoSpecial1Ab", false)]
    public void IsValidPassword_ShouldReturnExpected(string password, bool expected)
    {
        var svc = new ValidationService(null!);
        svc.IsValidPassword(password).Should().Be(expected);
    }

    #endregion
}
