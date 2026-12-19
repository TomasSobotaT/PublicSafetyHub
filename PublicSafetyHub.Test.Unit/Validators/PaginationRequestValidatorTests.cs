using PublicSafetyHub.Localization.Server.Validation;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Base.Filtering;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

public class PaginationRequestValidatorTests
{
    [Fact]
    public void Validate_WhenOffsetExceedsIntMaxValue_ReturnsValidationError()
    {
        var validator = new PaginationRequestValidator(TestLocalizer.Create<ValidationMessages>());
        var request = new PaginationRequest
        {
            PageNumber = int.MaxValue,
            PageSize = 100,
        };

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(PaginationRequest.PageNumber), error.PropertyName);
    }
}
