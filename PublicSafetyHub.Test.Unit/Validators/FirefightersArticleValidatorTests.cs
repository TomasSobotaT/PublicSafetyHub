using PublicSafetyHub.Localization.Server.Validation;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Integration.IntegrationModels;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class FirefightersArticleValidatorTests
{
    [Theory]
    [InlineData(" ", "Test content", "https://example.com/article", true)]
    [InlineData("Test title", " ", "https://example.com/article", true)]
    [InlineData("Test title", "Test content", null, true)]
    [InlineData("Test title", "Test content", "articles/1", true)]
    [InlineData("Test title", "Test content", "https://example.com/article", false)]
    public void FirefightersArticle_WhenRequestIsInvalid_ShouldNotPassValidation(string title, string content, string originUrl, bool hasPublishedAt)
    {
        var validator = new FirefightersArticleValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new FirefightersArticle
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
    public void FirefightersArticle_WhenTitleOrUrlIsTooLong_ShouldNotPassValidation(int titleLength, int urlPathLength)
    {
        var validator = new FirefightersArticleValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new FirefightersArticle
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
    public void FirefightersArticle_WhenRequestIsValid_ShouldPassValidation()
    {
        var validator = new FirefightersArticleValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new FirefightersArticle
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
