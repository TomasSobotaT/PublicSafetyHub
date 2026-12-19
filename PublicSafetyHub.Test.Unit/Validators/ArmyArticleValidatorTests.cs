using PublicSafetyHub.Localization.Server.Validation;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Integration.IntegrationModels;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class ArmyArticleValidatorTests
{
    [Theory]
    [InlineData(" ", "Test content", "https://example.com/article")]
    [InlineData("Test title", " ", "https://example.com/article")]
    [InlineData("Test title", "Test content", null)]
    [InlineData("Test title", "Test content", "articles/1")]
    public void ArmyArticle_WhenRequestIsInvalid_ShouldNotPassValidation(string title, string content, string originUrl)
    {
        var validator = new ArmyArticleValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new ArmyArticle
        {
            Title = title,
            Description = content,
            OriginUrl = originUrl
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(401, 1)]
    [InlineData(10, 2049)]
    public void ArmyArticle_WhenTitleOrUrlIsTooLong_ShouldNotPassValidation(int titleLength, int urlPathLength)
    {
        var validator = new ArmyArticleValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new ArmyArticle
        {
            Title = new string('a', titleLength),
            Description = "Test content",
            OriginUrl = "https://example.com/" + new string('a', urlPathLength)
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ArmyArticle_WhenRequestIsValid_ShouldPassValidation()
    {
        var validator = new ArmyArticleValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new ArmyArticle
        {
            Title = "Test title",
            Description = "Test content",
            OriginUrl = "https://example.com/article",
            PublishedAt = null
        };

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
    }
}
