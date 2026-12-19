using PublicSafetyHub.Localization.Server.Validation;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Models.Logging;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Validators;

[Trait("Category", "Unit")]
[Trait("Feature", "Validators")]
public class LogFilterValidatorTests
{
    public static readonly object[][] InvalidValidInputs =
    [
        [
            new string[] { "Info" },
            null,
            null,
            "TestCategory",
            "TestSearchValue",
            "TestTraceId"
        ],
        [
            new string[] { "Information", "Warning" },
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Local),
            null,
            "TestCategory",
            "TestSearchValue",
            "TestTraceId"
        ],
        [
            new string[] { "Information", "Warning" },
            new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            "TestCategory",
            "TestSearchValue",
            "TestTraceId"
        ],
        [
            new string[] { "Information", "Warning" },
            null,
            null,
            new string('a', 513),
            "TestSearchValue",
            "TestTraceId"
        ],
        [
            new string[] { "Information", "Warning" },
            null,
            null,
            "TestCategory",
            "TestSearchValue",
            new string('a', 129)
        ]
    ];

    [Fact]
    public void LogFilter_WhenRequestIsValid_ShouldNotHaveValidationErrors()
    {
        var validator = new LogFilterValidator(TestLocalizer.Create<ValidationMessages>());
        var filter = new LogFilter
        {
            Levels = ["Information", "Warning"],
            DateFrom = null,
            DateTo = null,
            Category = "TestCategory",
            SearchValue = "TestSearchValue",
            TraceId = "TestTraceId"
        };

        var result = validator.Validate(filter);

        Assert.True(result.IsValid);
    }

    [Theory]
    [MemberData(nameof(InvalidValidInputs))]
    public void LogFilter_WhenRequestIsInvalid_ShouldHaveValidationErrors(string[] levels, DateTime? dateFrom, DateTime? dateTo, string category, string searchValue, string traceId)
    {
        var validator = new LogFilterValidator(TestLocalizer.Create<ValidationMessages>());
        var filter = new LogFilter
        {
            Levels = levels,
            DateFrom = dateFrom,
            DateTo = dateTo,
            Category = category,
            SearchValue = searchValue,
            TraceId = traceId
        };

        var result = validator.Validate(filter);

        Assert.False(result.IsValid);
    }
}
