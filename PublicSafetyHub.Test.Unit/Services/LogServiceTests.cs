using PublicSafetyHub.Localization.Server.Api;
using System.Linq.Expressions;
using AutoMapper;
using FluentValidation;
using Moq;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.Specifications;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Models.Logging;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Logs")]
public class LogServiceTests
{
    private readonly Mock<ILogRepository> logRepositoryMock;
    private readonly Mock<IMapper> mapperMock;
    private readonly Mock<IValidator<PaginationRequest>> paginationRequestValidatorMock;
    private readonly Mock<IValidator<LogFilter>> logFilterValidatorMock;
    private readonly LogService logService;

    public LogServiceTests()
    {
        logRepositoryMock = new Mock<ILogRepository>();
        mapperMock = new Mock<IMapper>();
        paginationRequestValidatorMock = new Mock<IValidator<PaginationRequest>>();
        logFilterValidatorMock = new Mock<IValidator<LogFilter>>();

        logService = new LogService(
            logRepositoryMock.Object,
            mapperMock.Object,
            paginationRequestValidatorMock.Object,
            logFilterValidatorMock.Object,
            TestLocalizer.Create<ApiMessages>());
    }

    [Fact]
    public async Task GetLogsAsync_WhenRequestIsValid_ReturnsLogsAsync()
    {
        var request = new FilteredRequest<LogFilter>
        {
            PageNumber = 1,
            PageSize = 20
        };

        var expectedPage = new PagedResult<Log>
        {
            Items = [new Log { Id = Guid.NewGuid(), Message = "Test log" }],
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 20
        };

        paginationRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        logRepositoryMock.Setup(x => x.GetPagedAsync(It.IsAny<ISpecification<LogEntity>>(), request, It.IsAny<Expression<Func<LogEntity, Log>>>(), true, false))
            .ReturnsAsync(expectedPage);

        var result = await logService.GetLogsAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Items);
    }

    [Fact]
    public async Task GetLogsAsync_WhenFilterIsInvalid_ReturnsValidationErrorAsync()
    {
        var request = new FilteredRequest<LogFilter>
        {
            Filter = new LogFilter { Levels = ["InvalidLevel"] }
        };

        paginationRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        logFilterValidatorMock.Setup(x => x.ValidateAsync(request.Filter, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult([new FluentValidation.Results.ValidationFailure(nameof(LogFilter.Levels), "Invalid log level.")]));

        var result = await logService.GetLogsAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task GetCategoriesAsync_WhenRequestIsValid_ReturnsCategoriesAsync()
    {
        var request = new FilteredRequest<LogCategoryFilter>
        {
            Filter = new LogCategoryFilter { SearchValue = "Auth" }
        };

        var expectedPage = new PagedResult<string>
        {
            Items = ["PublicSafetyHub.Application.Services.AuthService"],
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 20
        };

        paginationRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        logRepositoryMock.Setup(x => x.GetCategoriesAsync("Auth", request))
            .ReturnsAsync(expectedPage);

        var result = await logService.GetCategoriesAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Items);
    }

    [Fact]
    public async Task GetCategoriesAsync_WhenSearchValueExceedsLimit_ReturnsValidationErrorAsync()
    {
        var request = new FilteredRequest<LogCategoryFilter>
        {
            Filter = new LogCategoryFilter { SearchValue = new string('a', 513) }
        };

        paginationRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        var result = await logService.GetCategoriesAsync(request);

        logRepositoryMock.Verify(x => x.GetCategoriesAsync(It.IsAny<string>(), It.IsAny<PaginationRequest>()), Times.Never);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task GetLogAsync_WhenLogExists_ReturnsLogAsync()
    {
        var logId = Guid.NewGuid();
        var entity = new LogEntity { Id = logId, Message = "Sample log" };
        var mappedLog = new Log { Id = logId, Message = "Sample log" };

        logRepositoryMock.Setup(x => x.GetAsync(logId)).ReturnsAsync(entity);
        mapperMock.Setup(x => x.Map<Log>(entity)).Returns(mappedLog);

        var result = await logService.GetLogAsync(logId);

        Assert.True(result.IsSuccess);
        Assert.Equal(logId, result.Value.Id);
    }

    [Fact]
    public async Task GetLogAsync_WhenLogDoesNotExist_ReturnsNotFoundAsync()
    {
        var logId = Guid.NewGuid();

        logRepositoryMock.Setup(x => x.GetAsync(logId)).ReturnsAsync((LogEntity)null);

        var result = await logService.GetLogAsync(logId);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }
}
