using PublicSafetyHub.Localization.Server.Auth;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Models.Auth.Requests;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class ResendEmailConfirmationRequestValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("invalid-email")]
    public void ResendEmailConfirmationRequest_WhenRequestIsInvalid_ShouldNotPassValidation(string email)
    {
        var validator = new ResendEmailConfirmationRequestValidator(TestLocalizer.Create<AuthMessages>());
        var request = new ResendEmailConfirmationRequest
        {
            Email = email
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ResendEmailConfirmationRequest_WhenEmailIsTooLong_ShouldNotPassValidation()
    {
        var validator = new ResendEmailConfirmationRequestValidator(TestLocalizer.Create<AuthMessages>());
        var request = new ResendEmailConfirmationRequest
        {
            Email = new string('a', 245) + "@example.com"
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ResendEmailConfirmationRequest_WhenRequestIsValid_ShouldPassValidation()
    {
        var validator = new ResendEmailConfirmationRequestValidator(TestLocalizer.Create<AuthMessages>());
        var request = new ResendEmailConfirmationRequest
        {
            Email = "test@example.com"
        };

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
    }
}
