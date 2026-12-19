using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Localization.Server.Auth;
using PublicSafetyHub.Models.Auth.Requests;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class RegisterUserRequestValidatorTests
{
    private readonly RegisterUserRequestValidator validator = new(new StringLocalizer<AuthMessages>(new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance)));

    [Theory]
    [InlineData("invalid-email", "TestPassword", "TestPassword")]
    [InlineData("test@example.com", "TestPassword", null)]
    [InlineData("test@example.com", "TestPassword", "testPassword")]
    public void RegisterUserRequest_WhenRequestIsInvalid_ShouldNotPassValidation(string email, string password, string confirmPassword)
    {
        var request = new RegisterUserRequest
        {
            Email = email,
            Password = password,
            ConfirmPassword = confirmPassword
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(11)]
    [InlineData(129)]
    public void RegisterUserRequest_WhenPasswordLengthIsOutsideLimits_ShouldNotPassValidation(int length)
    {
        var password = new string('a', length);
        var request = new RegisterUserRequest
        {
            Email = "test@example.com",
            Password = password,
            ConfirmPassword = password
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(12)]
    [InlineData(128)]
    public void RegisterUserRequest_WhenPasswordLengthIsWithinLimits_ShouldPassValidation(int length)
    {
        var password = new string('a', length);
        var request = new RegisterUserRequest
        {
            Email = "test@example.com",
            Password = password,
            ConfirmPassword = password
        };

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
    }
}
