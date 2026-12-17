using Microsoft.Extensions.Logging;
using Moq;
using PublicSafetyHub.AI.Services.Interfaces;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using Xunit;

namespace PublicSafetyHub.Tests.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Articles")]
public class ArticleEmbeddingServiceTests
{
    private readonly Mock<IArticleRepository> articleRepositoryMock;
    private readonly Mock<IEmbeddingService> embeddingServiceMock;
    private readonly Mock<IUnitOfWork> unitOfWorkMock;
    private readonly Mock<IArticleEmbeddingOptions> articleEmbeddingOptionsMock;
    private readonly ArticleEmbeddingService articleEmbeddingService;
    private readonly Mock<ILogger<ArticleEmbeddingService>> loggerMock;

    public ArticleEmbeddingServiceTests()
    {
        articleRepositoryMock = new Mock<IArticleRepository>();
        embeddingServiceMock = new Mock<IEmbeddingService>();
        unitOfWorkMock = new Mock<IUnitOfWork>();
        articleEmbeddingOptionsMock = new Mock<IArticleEmbeddingOptions>();
        loggerMock = new Mock<ILogger<ArticleEmbeddingService>>();
        articleEmbeddingService = new ArticleEmbeddingService(
            articleRepositoryMock.Object,
            embeddingServiceMock.Object,
            unitOfWorkMock.Object,
            articleEmbeddingOptionsMock.Object,
            loggerMock.Object
        );
    }

    [Fact]
    public async Task GenerateBatchAsync_ShouldReturnValue_WhenCalledWithValidInputNotProcessedAsync()
    {
        var entities = new List<ArticleEntity>
        {
            new() { Id = 1, Title = "Title 1", Content = "Content 1" },
            new() { Id = 2, Title = "Title 2", Content = "Content 2" }
        };

        var vectorDictionary = new Dictionary<int, float[]>
        {
            { 1, [ 0.1f, 0.2f ] },
            { 2, [ 0.3f, 0.4f ] }
        };

        articleRepositoryMock.Setup(repo => repo.GetArticlesWithoutEmbeddingAsync(It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(entities);
        articleEmbeddingOptionsMock.Setup(options => options.BatchSize).Returns(10);
        embeddingServiceMock.Setup(service => service.GenerateAsync(It.IsAny<Dictionary<int, string>>()))
            .ReturnsAsync(vectorDictionary);

        var lastCheckedArticleId = await articleEmbeddingService.GenerateBatchAsync(0);

        articleRepositoryMock.Verify(repo => repo.Update(It.IsAny<ArticleEntity>()), Times.Exactly(2));
        unitOfWorkMock.Verify(uow => uow.SaveChangesAsync(), Times.Once);

        Assert.Equal(2, lastCheckedArticleId);
    }

    [Fact]
    public async Task GenerateBatchAsync_ShouldReturnNull_WhenCalledWithValidInputAlreadyProcessedAsync()
    {
        articleRepositoryMock.Setup(repo => repo.GetArticlesWithoutEmbeddingAsync(It.IsAny<int>(), It.IsAny<int>()))
         .ReturnsAsync([]);

        var result = await articleEmbeddingService.GenerateBatchAsync(0);
        Assert.Null(result);
    }
}
