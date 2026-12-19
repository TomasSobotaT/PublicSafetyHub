using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Models.Logging;
using Xunit;

namespace PublicSafetyHub.Tests.Validators;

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

    [Theory]
    [InlineData(null, null, "TestCategory", "TestSearchValue", "TestTraceId")]
    public void LogFilter_WhenRequestIsValid_ShouldNotHaveValidationErrors(DateTime? dateFrom, DateTime? dateTo, string category, string searchValue, string traceId)
    {
        var validator = new LogFilterValidator();
        var filter = new LogFilter
        {
            Levels = ["Information", "Warning"],
            DateFrom = dateFrom,
            DateTo = dateTo,
            Category = category,
            SearchValue = searchValue,
            TraceId = traceId
        };

        var result = validator.Validate(filter);

        Assert.True(result.IsValid);
    }

    [Theory]
    [MemberData(nameof(InvalidValidInputs))]
    public void LogFilter_WhenRequestIsInvalid_ShouldHaveValidationErrors(
        string[] levels,
        DateTime? dateFrom,
        DateTime? dateTo,
        string category,
        string searchValue,
        string traceId)
    {
        var validator = new LogFilterValidator();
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
