using PublicSafetyHub.Localization.Server.Auth;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Models.Auth.Requests;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class DeleteUserRequestValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void DeleteUserRequest_WhenRequestIsInvalid_ShouldNotPassValidation(string password)
    {
        var validator = new DeleteUserRequestValidator(TestLocalizer.Create<AuthMessages>());
        var request = new DeleteUserRequest
        {
            Password = password
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void DeleteUserRequest_WhenPasswordIsTooLong_ShouldNotPassValidation()
    {
        var validator = new DeleteUserRequestValidator(TestLocalizer.Create<AuthMessages>());
        var request = new DeleteUserRequest
        {
            Password = new string('a', 129)
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void DeleteUserRequest_WhenRequestIsValid_ShouldPassValidation()
    {
        var validator = new DeleteUserRequestValidator(TestLocalizer.Create<AuthMessages>());
        var request = new DeleteUserRequest
        {
            Password = new string('a', 128)
        };

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
    }
}
