using PublicSafetyHub.Localization.Server.Validation;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Models.Articles;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class ArticleFilterValidatorTests
{
    [Theory]
    [InlineData("unknown", "FullText")]
    [InlineData("1", "FullText")]
    [InlineData("Police", "unknown")]
    [InlineData("Police", "1")]
    public void ArticleFilter_WhenRequestIsInvalid_ShouldNotPassValidation(string type, string searchMode)
    {
        var validator = new ArticleFilterValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new ArticleFilter
        {
            Type = type,
            SearchMode = searchMode
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(" ", " ")]
    [InlineData("police", "fulltext")]
    public void ArticleFilter_WhenRequestIsValid_ShouldPassValidation(string type, string searchMode)
    {
        var validator = new ArticleFilterValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new ArticleFilter
        {
            Type = type,
            SearchMode = searchMode
        };

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ArticleFilter_WhenPublishedRangeIsReversed_ShouldNotPassValidation()
    {
        var validator = new ArticleFilterValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new ArticleFilter
        {
            PublishedFrom = new DateOnly(2026, 12, 2),
            PublishedTo = new DateOnly(2026, 12, 1)
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ArticleFilter_WhenOnlyOnePublishedDateIsSet_ShouldPassValidation(bool hasPublishedFrom)
    {
        var validator = new ArticleFilterValidator(TestLocalizer.Create<ValidationMessages>());
        var date = new DateOnly(2026, 12, 1);
        var request = new ArticleFilter
        {
            PublishedFrom = hasPublishedFrom ? date : null,
            PublishedTo = hasPublishedFrom ? null : date
        };

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
    }
}
