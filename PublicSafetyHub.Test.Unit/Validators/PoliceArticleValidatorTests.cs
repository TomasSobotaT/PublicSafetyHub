using PublicSafetyHub.Localization.Server.Validation;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Integration.IntegrationModels;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class PoliceArticleValidatorTests
{
    [Theory]
    [InlineData(" ", "Test content", "https://example.com/article", true)]
    [InlineData("Test title", " ", "https://example.com/article", true)]
    [InlineData("Test title", "Test content", null, true)]
    [InlineData("Test title", "Test content", "articles/1", true)]
    [InlineData("Test title", "Test content", "https://example.com/article", false)]
    public void PoliceArticle_WhenRequestIsInvalid_ShouldNotPassValidation(string title, string content, string originUrl, bool hasPublishedAt)
    {
        var validator = new PoliceArticleValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new PoliceArticle
        {
            Title = title,
            Content = content,
            OriginUrl = originUrl,
            PublishedAt = hasPublishedAt ? new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) : null
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(401, 1)]
    [InlineData(10, 2049)]
    public void PoliceArticle_WhenTitleOrUrlIsTooLong_ShouldNotPassValidation(int titleLength, int urlPathLength)
    {
        var validator = new PoliceArticleValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new PoliceArticle
        {
            Title = new string('a', titleLength),
            Content = "Test content",
            OriginUrl = "https://example.com/" + new string('a', urlPathLength),
            PublishedAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void PoliceArticle_WhenRequestIsValid_ShouldPassValidation()
    {
        var validator = new PoliceArticleValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new PoliceArticle
        {
            Title = "Test title",
            Content = "Test content",
            OriginUrl = "https://example.com/article",
            PublishedAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
    }
}
