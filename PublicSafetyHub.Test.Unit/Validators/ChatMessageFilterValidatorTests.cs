using PublicSafetyHub.Localization.Server.Validation;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Models.Chat;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class ChatMessageFilterValidatorTests
{
    [Theory]
    [InlineData(10L, 20L)]
    [InlineData(0L, 20L)]
    [InlineData(0L, -1L)]
    [InlineData(0L, 0L)]
    public void ChatMessageFilter_WhenRequestIsInvalid_ShouldNotPassValidation(long? beforeSequence, long? afterSequence)
    {
        var validator = new ChatMessageFilterValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new ChatMessageFilter
        {
            BeforeSequence = beforeSequence,
            AfterSequence = afterSequence
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(null, 20L)]
    [InlineData(10L, null)]
    [InlineData(null, null)]
    public void ChatMessageFilter_WhenRequestIsValid_ShouldPassValidation(long? beforeSequence, long? afterSequence)
    {
        var validator = new ChatMessageFilterValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new ChatMessageFilter
        {
            BeforeSequence = beforeSequence,
            AfterSequence = afterSequence
        };

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
    }
}
