using PublicSafetyHub.Localization.Server.Api;
using AutoMapper;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using PublicSafetyHub.AI.Services.Interfaces;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Models.Articles;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Articles")]
public class ArticleServiceTests
{
    private readonly Mock<IArticleRepository> articleRepositoryMock;
    private readonly Mock<IMapper> mapperMock;
    private readonly Mock<IValidator<PaginationRequest>> paginationValidatorMock;
    private readonly Mock<IValidator<ArticleFilter>> articleFilterValidatorMock;
    private readonly Mock<IEmbeddingService> embeddingServiceMock;
    private readonly Mock<IOpenAiOptions> openAiOptionsMock;
    private readonly ArticleService articleService;

    public ArticleServiceTests()
    {
        articleRepositoryMock = new Mock<IArticleRepository>();
        mapperMock = new Mock<IMapper>();
        paginationValidatorMock = new Mock<IValidator<PaginationRequest>>();
        articleFilterValidatorMock = new Mock<IValidator<ArticleFilter>>();
        embeddingServiceMock = new Mock<IEmbeddingService>();
        openAiOptionsMock = new Mock<IOpenAiOptions>();
        articleService = new ArticleService(
            articleRepositoryMock.Object,
            mapperMock.Object,
            paginationValidatorMock.Object,
            articleFilterValidatorMock.Object,
            embeddingServiceMock.Object,
            Mock.Of<ISearchEmbeddingService>(),
            openAiOptionsMock.Object,
            TestLocalizer.Create<ApiMessages>());
    }

    [Fact]
    public async Task GetArticleById_ShouldReturnArticle_WhenIdIsValidAsync()
    {
        var id = 1;

        var entity = new ArticleEntity
        {
            Id = id,
            Title = "Sample Article",
            OriginUrl = "https://example.com/article"
        };

        articleRepositoryMock.Setup(repo => repo.GetAsync(id)).ReturnsAsync(entity);

        mapperMock.Setup(mapper => mapper.Map<Article>(entity)).Returns(new Article
        {
            Id = entity.Id,
            Title = entity.Title,
            OriginUrl = entity.OriginUrl
        });

        var result = await articleService.GetArticleByIdAsync(id);

        Assert.True(result.IsSuccess);
        Assert.Equal(entity.Id, result.Value.Id);
        Assert.Equal(entity.Title, result.Value.Title);
        Assert.Equal(entity.OriginUrl, result.Value.OriginUrl);
    }

    [Fact]
    public async Task GetArticleById_ShouldNotReturnArticle_WhenIdIsNotValidAsync()
    {
        var id = 0;

        articleRepositoryMock.Setup(repo => repo.GetAsync(id)).ReturnsAsync((ArticleEntity)null);
        var result = await articleService.GetArticleByIdAsync(id);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task GetArticles_ShouldReturnValidationError_WhenPaginationRequestIsInvalidAsync()
    {
        var filteredRequest = new FilteredRequest<ArticleFilter>
        {
            PageNumber = -1,
            PageSize = 10
        };

        var validationResult = new ValidationResult(
        [
            new ValidationFailure(nameof(PaginationRequest.PageNumber), "Page number must be greater than or equal to 1.")
        ]);

        paginationValidatorMock.Setup(v => v.ValidateAsync(filteredRequest, default)).ReturnsAsync(validationResult);
        var result = await articleService.GetArticlesAsync(filteredRequest, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("Page number must be greater than or equal to 1.", result.Error.Message);
    }
}
