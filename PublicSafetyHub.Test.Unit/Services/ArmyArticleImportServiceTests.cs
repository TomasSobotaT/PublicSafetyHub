using FluentValidation;
using Microsoft.Extensions.Logging;
using Moq;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Integration.IntegrationModels;
using PublicSafetyHub.Integration.Repositories.Interfaces;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Articles")]
public class ArmyArticleImportServiceTests
{
    private readonly Mock<IArmyArticlesRepository> armyArticlesRepositoryMock;
    private readonly Mock<IArticleRepository> articleRepositoryMock;
    private readonly Mock<IUnitOfWork> unitOfWorkMock;
    private readonly Mock<IValidator<ArmyArticle>> armyArticleValidatorMock;
    private readonly Mock<ILogger<ArmyArticleImportService>> loggerMock;
    private readonly ArmyArticleImportService armyArticleImportService;

    public ArmyArticleImportServiceTests()
    {
        armyArticlesRepositoryMock = new Mock<IArmyArticlesRepository>();
        articleRepositoryMock = new Mock<IArticleRepository>();
        unitOfWorkMock = new Mock<IUnitOfWork>();
        armyArticleValidatorMock = new Mock<IValidator<ArmyArticle>>();
        loggerMock = new Mock<ILogger<ArmyArticleImportService>>();
        armyArticleImportService = new ArmyArticleImportService(
            armyArticlesRepositoryMock.Object,
            articleRepositoryMock.Object,
            unitOfWorkMock.Object,
            armyArticleValidatorMock.Object,
            loggerMock.Object);
    }

    [Fact]
    public async Task ImportAsync_WhenCalled_ImportsArticlesAsync()
    {
        armyArticlesRepositoryMock.Setup(repo => repo.GetArticlesAsync())
            .ReturnsAsync(
            [
                new ArmyArticle { OriginUrl = "https://example.com/article1", Title = "Title 1", Description = "Description 1" },
                new ArmyArticle { OriginUrl = "https://example.com/article2", Title = "Title 2", Description = "Description 2" }
            ]);

        articleRepositoryMock.Setup(repo => repo.GetExistingOriginUrlsAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(["https://example.com/article1"]);

        armyArticleValidatorMock.Setup(validator => validator.ValidateAsync(It.IsAny<ArmyArticle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        await armyArticleImportService.ImportAsync();

        articleRepositoryMock.Verify(repo => repo.AddAsync(It.IsAny<ArticleEntity>()), Times.Once);
        unitOfWorkMock.Verify(uow => uow.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ImportAsync_WhenNoValidArticles_ImportsNoArticlesAsync()
    {
        armyArticlesRepositoryMock.Setup(repo => repo.GetArticlesAsync())
            .ReturnsAsync(
            [
                new ArmyArticle { OriginUrl = "", Title = "", Description = "" },
            ]);

        articleRepositoryMock.Setup(repo => repo.GetExistingOriginUrlsAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(["https://example.com/article1"]);

        armyArticleValidatorMock.Setup(validator => validator.ValidateAsync(It.IsAny<ArmyArticle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult([new FluentValidation.Results.ValidationFailure("PropertyName", "ErrorMessage")]));

        await armyArticleImportService.ImportAsync();

        articleRepositoryMock.Verify(repo => repo.AddAsync(It.IsAny<ArticleEntity>()), Times.Never);
        unitOfWorkMock.Verify(uow => uow.SaveChangesAsync(), Times.Never);
    }
}
