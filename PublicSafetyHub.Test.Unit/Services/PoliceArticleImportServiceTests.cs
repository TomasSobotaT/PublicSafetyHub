using FluentValidation;
using Microsoft.Extensions.Logging;
using Moq;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Integration.IntegrationModels;
using PublicSafetyHub.Integration.Repositories.Interfaces;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Articles")]
public class PoliceArticleImportServiceTests
{
    private readonly Mock<IPoliceArticlesRepository> policeArticlesRepositoryMock;
    private readonly Mock<IArticleRepository> articleRepositoryMock;
    private readonly Mock<IUnitOfWork> unitOfWorkMock;
    private readonly Mock<IValidator<PoliceArticle>> policeArticleValidatorMock;
    private readonly Mock<ILogger<PoliceArticleImportService>> loggerMock;
    private readonly PoliceArticleImportService policeArticleImportService;

    public PoliceArticleImportServiceTests()
    {
        policeArticlesRepositoryMock = new Mock<IPoliceArticlesRepository>();
        articleRepositoryMock = new Mock<IArticleRepository>();
        unitOfWorkMock = new Mock<IUnitOfWork>();
        policeArticleValidatorMock = new Mock<IValidator<PoliceArticle>>();
        loggerMock = new Mock<ILogger<PoliceArticleImportService>>();
        policeArticleImportService = new PoliceArticleImportService(
            policeArticlesRepositoryMock.Object,
            articleRepositoryMock.Object,
            unitOfWorkMock.Object,
            policeArticleValidatorMock.Object,
            loggerMock.Object);
    }

    [Fact]
    public async Task ImportAsync_WhenCalled_ShouldImportArticlesAsync()
    {
        var publishedAt = DateTime.UtcNow.AddHours(-1);

        policeArticlesRepositoryMock.Setup(x => x.GetListAsync(1))
            .ReturnsAsync(
            [
                new PoliceArticleLink { OriginUrl = "https://policie.gov.cz/article1", PublishedOn = DateOnly.FromDateTime(publishedAt) },
                new PoliceArticleLink { OriginUrl = "https://policie.gov.cz/article2", PublishedOn = DateOnly.FromDateTime(publishedAt) }
            ]);

        policeArticlesRepositoryMock.Setup(x => x.GetListAsync(2))
            .ReturnsAsync([]);

        articleRepositoryMock.Setup(x => x.GetExistingOriginUrlsAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(["https://policie.gov.cz/article1"]);

        policeArticlesRepositoryMock.Setup(x => x.GetArticleAsync("https://policie.gov.cz/article2"))
            .ReturnsAsync(new PoliceArticle
            {
                OriginUrl = "https://policie.gov.cz/article2",
                Title = "Test Title",
                Content = "Test Content",
                PublishedAt = publishedAt
            });

        policeArticleValidatorMock.Setup(x => x.ValidateAsync(It.IsAny<PoliceArticle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        await policeArticleImportService.ImportAsync();

        articleRepositoryMock.Verify(
            x => x.AddAsync(It.Is<ArticleEntity>(a =>
                a.OriginUrl == "https://policie.gov.cz/article2" &&
                a.Type == ArticleType.Police)),
            Times.Once);
        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ImportAsync_WhenArticleIsInvalid_ShouldNotImportArticlesAsync()
    {
        var publishedAt = DateTime.UtcNow.AddHours(-1);

        policeArticlesRepositoryMock.Setup(x => x.GetListAsync(1))
            .ReturnsAsync(
            [
                new PoliceArticleLink { OriginUrl = "https://policie.gov.cz/article1", PublishedOn = DateOnly.FromDateTime(publishedAt) }
            ]);

        policeArticlesRepositoryMock.Setup(x => x.GetListAsync(2))
            .ReturnsAsync([]);

        articleRepositoryMock.Setup(x => x.GetExistingOriginUrlsAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync([]);

        policeArticlesRepositoryMock.Setup(x => x.GetArticleAsync("https://policie.gov.cz/article1"))
            .ReturnsAsync(new PoliceArticle
            {
                OriginUrl = "",
                Title = "",
                Content = "",
                PublishedAt = publishedAt
            });

        policeArticleValidatorMock.Setup(x => x.ValidateAsync(It.IsAny<PoliceArticle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult([new FluentValidation.Results.ValidationFailure("Title", "Title is required.")]));

        await policeArticleImportService.ImportAsync();

        articleRepositoryMock.Verify(x => x.AddAsync(It.IsAny<ArticleEntity>()), Times.Never);
        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task ImportAsync_WhenArticleIsOutsidePeriod_ShouldNotImportArticlesAsync()
    {
        var latestPublishedAt = DateTime.UtcNow;

        articleRepositoryMock.Setup(x => x.GetLatestPublishedAtAsync(ArticleType.Police))
            .ReturnsAsync(latestPublishedAt);

        policeArticlesRepositoryMock.Setup(x => x.GetListAsync(1))
            .ReturnsAsync(
            [
                new PoliceArticleLink { OriginUrl = "https://policie.gov.cz/old-article", PublishedOn = DateOnly.FromDateTime(latestPublishedAt) }
            ]);

        policeArticlesRepositoryMock.Setup(x => x.GetListAsync(2))
            .ReturnsAsync([]);

        articleRepositoryMock.Setup(x => x.GetExistingOriginUrlsAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync([]);

        policeArticlesRepositoryMock.Setup(x => x.GetArticleAsync("https://policie.gov.cz/old-article"))
            .ReturnsAsync(new PoliceArticle
            {
                OriginUrl = "https://policie.gov.cz/old-article",
                Title = "Old Title",
                Content = "Old Content",
                PublishedAt = latestPublishedAt.AddDays(-5)
            });

        policeArticleValidatorMock.Setup(x => x.ValidateAsync(It.IsAny<PoliceArticle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        await policeArticleImportService.ImportAsync();

        articleRepositoryMock.Verify(x => x.AddAsync(It.IsAny<ArticleEntity>()), Times.Never);
        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task ImportAsync_WhenExceptionOccursOnOneArticle_ShouldImportRemainingArticlesAsync()
    {
        var publishedAt = DateTime.UtcNow.AddHours(-1);

        policeArticlesRepositoryMock.Setup(x => x.GetListAsync(1))
            .ReturnsAsync(
            [
                new PoliceArticleLink { OriginUrl = "https://policie.gov.cz/broken", PublishedOn = DateOnly.FromDateTime(publishedAt) },
                new PoliceArticleLink { OriginUrl = "https://policie.gov.cz/valid", PublishedOn = DateOnly.FromDateTime(publishedAt) }
            ]);

        policeArticlesRepositoryMock.Setup(x => x.GetListAsync(2))
            .ReturnsAsync([]);

        articleRepositoryMock.Setup(x => x.GetExistingOriginUrlsAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync([]);

        policeArticlesRepositoryMock.Setup(x => x.GetArticleAsync("https://policie.gov.cz/broken"))
            .ThrowsAsync(new Exception("Test exception"));

        policeArticlesRepositoryMock.Setup(x => x.GetArticleAsync("https://policie.gov.cz/valid"))
            .ReturnsAsync(new PoliceArticle
            {
                OriginUrl = "https://policie.gov.cz/valid",
                Title = "Valid Title",
                Content = "Valid Content",
                PublishedAt = publishedAt
            });

        policeArticleValidatorMock.Setup(x => x.ValidateAsync(It.IsAny<PoliceArticle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        await policeArticleImportService.ImportAsync();

        articleRepositoryMock.Verify(
            x => x.AddAsync(It.Is<ArticleEntity>(a => a.OriginUrl == "https://policie.gov.cz/valid")),
            Times.Once);
        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }
}
