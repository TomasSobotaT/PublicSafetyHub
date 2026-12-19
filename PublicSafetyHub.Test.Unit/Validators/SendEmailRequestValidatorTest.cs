using PublicSafetyHub.Localization.Server.Validation;
using PublicSafetyHub.AI.AIModels.Email;
using PublicSafetyHub.Application.Validators;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class SendEmailRequestValidatorTest
{
    [Theory]
    [InlineData("test@example.com;test@example.com", "Test Subject", "Test Body")]
    [InlineData("", "Test Subject", "Test Body")]
    [InlineData("test@example.com", "", "Test Body")]
    public void SendEmail_WhenRequestIsInValid_ShouldNotPassValidation(string to, string subject, string body)
    {
        var validator = new SendEmailRequestValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new SendEmailRequest
        {
            To = to,
            Subject = subject,
            Body = body
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void SendEmail_WhenRequestIsValid_ShouldPassValidation()
    {
        var validator = new SendEmailRequestValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new SendEmailRequest
        {
            To = "test@example.com",
            Subject = "Test Subject",
            Body = "Test Body"
        };

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }
}
