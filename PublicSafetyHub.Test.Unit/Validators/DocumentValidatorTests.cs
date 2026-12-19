using PublicSafetyHub.Localization.Server.Validation;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Models.Documents;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class DocumentValidatorTests
{
    [Theory]
    [InlineData(" ", "Test content", null)]
    [InlineData("Test title", " ", null)]
    [InlineData("Test title", "Test content", "documents/1")]
    [InlineData("Test title", "Test content", "https://user:password@example.com/document")]
    [InlineData("Test title", "Test content", "ftp://example.com/document")]
    public void Document_WhenRequestIsInvalid_ShouldNotPassValidation(string title, string body, string url)
    {
        var validator = new DocumentValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new Document
        {
            Title = title,
            Body = body,
            Url = url
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(513, 1)]
    [InlineData(10, 2049)]
    public void Document_WhenTitleOrUrlIsTooLong_ShouldNotPassValidation(int titleLength, int urlPathLength)
    {
        var validator = new DocumentValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new Document
        {
            Title = new string('a', titleLength),
            Body = "Test content",
            Url = "https://example.com/" + new string('a', urlPathLength)
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://example.com/article")]
    public void Document_WhenRequestIsValid_ShouldPassValidation(string url)
    {
        var validator = new DocumentValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new Document
        {
            Title = "Test title",
            Body = "Test content",
            Url = url
        };

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
    }
}
