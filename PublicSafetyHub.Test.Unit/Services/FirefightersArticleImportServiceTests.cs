using FluentValidation;
using Microsoft.Extensions.Logging;
using Moq;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Integration.IntegrationModels;
using PublicSafetyHub.Integration.Repositories.Interfaces;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Articles")]
public class FirefightersArticleImportServiceTests
{
    private readonly Mock<IFirefightersArticlesRepository> firefightersArticlesRepositoryMock;
    private readonly Mock<IArticleRepository> articleRepositoryMock;
    private readonly Mock<IUnitOfWork> unitOfWorkMock;
    private readonly Mock<IFirefightersArticleImportOptions> firefightersArticleImportOptionsMock;
    private readonly Mock<IValidator<FirefightersArticle>> firefightersArticleValidatorMock;
    private readonly Mock<ILogger<FirefightersArticleImportService>> loggerMock;
    private readonly FirefightersArticleImportService firefightersArticleImportService;

    public FirefightersArticleImportServiceTests()
    {
        firefightersArticlesRepositoryMock = new Mock<IFirefightersArticlesRepository>();
        articleRepositoryMock = new Mock<IArticleRepository>();
        unitOfWorkMock = new Mock<IUnitOfWork>();
        firefightersArticleImportOptionsMock = new Mock<IFirefightersArticleImportOptions>();
        firefightersArticleValidatorMock = new Mock<IValidator<FirefightersArticle>>();
        loggerMock = new Mock<ILogger<FirefightersArticleImportService>>();
        firefightersArticleImportService = new FirefightersArticleImportService(
            firefightersArticlesRepositoryMock.Object,
            articleRepositoryMock.Object,
            unitOfWorkMock.Object,
            firefightersArticleImportOptionsMock.Object,
            firefightersArticleValidatorMock.Object,
            loggerMock.Object);
    }

    [Fact]
    public async Task ImportAsync_WhenCalled_ShouldImportArticlesAsync()
    {
        firefightersArticleImportOptionsMock
            .SetupGet(x => x.Username)
            .Returns("test username");

        firefightersArticleImportOptionsMock
            .SetupGet(x => x.Password)
            .Returns("test password");

        articleRepositoryMock.Setup(x => x.GetExistingOriginUrlsAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(["www.testurl.com"]);

        firefightersArticleValidatorMock.Setup(x => x.ValidateAsync(It.IsAny<FirefightersArticle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        firefightersArticlesRepositoryMock.Setup(x => x.GetArticleLinksFromEmailNewslettersAsync())
            .ReturnsAsync(["www.testurl2.com", "www.testurl3.com"]);

        firefightersArticlesRepositoryMock.Setup(x => x.GetArticleAsync(It.IsAny<string>()))
            .ReturnsAsync(new FirefightersArticle
            {
                OriginUrl = "www.testurl2.com",
                Title = "Test Title",
                Content = "Test Content",
            });

        await firefightersArticleImportService.ImportAsync();

        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ImportAsync_WhenCredentialsAreMissing_ShouldNotImportArticlesAsync()
    {
        firefightersArticleImportOptionsMock
            .SetupGet(x => x.Username)
            .Returns(string.Empty);

        firefightersArticleImportOptionsMock
            .SetupGet(x => x.Password)
            .Returns(string.Empty);

        await firefightersArticleImportService.ImportAsync();

        firefightersArticlesRepositoryMock.Verify(x => x.GetArticleLinksFromEmailNewslettersAsync(), Times.Never);
        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task ImportAsync_WhenExceptionOccurs_ShouldNotImportArticlesAsync()
    {
        firefightersArticleImportOptionsMock
            .SetupGet(x => x.Username)
            .Returns("test username");

        firefightersArticleImportOptionsMock
            .SetupGet(x => x.Password)
            .Returns("test password");

        articleRepositoryMock.Setup(x => x.GetExistingOriginUrlsAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(["www.testurl.com"]);

        firefightersArticleValidatorMock.Setup(x => x.ValidateAsync(It.IsAny<FirefightersArticle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        firefightersArticlesRepositoryMock.Setup(x => x.GetArticleLinksFromEmailNewslettersAsync())
            .ReturnsAsync(["www.testurl2.com"]);

        firefightersArticlesRepositoryMock.Setup(x => x.GetArticleAsync(It.IsAny<string>()))
            .ThrowsAsync(new Exception("Test exception"));

        await firefightersArticleImportService.ImportAsync();

        articleRepositoryMock.Verify(x => x.AddAsync(It.IsAny<ArticleEntity>()), Times.Never);
        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Never);
    }
}
