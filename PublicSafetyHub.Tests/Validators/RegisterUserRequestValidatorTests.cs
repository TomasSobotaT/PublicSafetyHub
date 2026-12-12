using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Models.Auth.Requests;
using Xunit;

namespace PublicSafetyHub.Tests.Validators;

public class RegisterUserRequestValidatorTests
{
    [Fact]
    public void Validate_ValidRegistration_Succeeds()
    {
        var request = new RegisterUserRequest
        {
            Email = "user@example.test",
            Password = "ExamplePassword1!",
            ConfirmPassword = "ExamplePassword1!"
        };

        var result = new RegisterUserRequestValidator().Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "ExamplePassword1!", "ExamplePassword1!", nameof(RegisterUserRequest.Email))]
    [InlineData("invalid", "ExamplePassword1!", "ExamplePassword1!", nameof(RegisterUserRequest.Email))]
    [InlineData("user@example.test", "short", "short", nameof(RegisterUserRequest.Password))]
    [InlineData("user@example.test", "ExamplePassword1!", "different", nameof(RegisterUserRequest.ConfirmPassword))]
    public void Validate_InvalidRegistration_ReportsField(string email, string password, string confirmation, string expectedField)
    {
        var request = new RegisterUserRequest
        {
            Email = email,
            Password = password,
            ConfirmPassword = confirmation
        };

        var result = new RegisterUserRequestValidator().Validate(request);

        Assert.False(result.IsValid);
        Assert.Equal(expectedField, Assert.Single(result.Errors).PropertyName);
    }
}
