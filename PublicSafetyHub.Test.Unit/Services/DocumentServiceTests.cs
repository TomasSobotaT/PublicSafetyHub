using PublicSafetyHub.Localization.Server.Api;
using AutoMapper;
using FluentValidation;
using Moq;
using PublicSafetyHub.AI.Services.Interfaces;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Integration.IntegrationModels;
using PublicSafetyHub.Integration.Repositories.Interfaces;
using PublicSafetyHub.Models.Documents;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Documents")]
public class DocumentServiceTests
{
    private readonly Mock<IDocumentSearchRepository> documentRepositoryMock;
    private readonly Mock<IValidator<Document>> documentValidatorMock;
    private readonly Mock<IMapper> mapperMock;
    private readonly Mock<IEmbeddingService> embeddingServiceMock;
    private readonly Mock<ISearchEmbeddingService> searchEmbeddingServiceMock;
    private readonly Mock<IOpenAiOptions> openAiOptionsMock;
    private readonly DocumentService documentService;

    public DocumentServiceTests()
    {
        documentRepositoryMock = new Mock<IDocumentSearchRepository>();
        documentValidatorMock = new Mock<IValidator<Document>>();
        mapperMock = new Mock<IMapper>();
        embeddingServiceMock = new Mock<IEmbeddingService>();
        searchEmbeddingServiceMock = new Mock<ISearchEmbeddingService>();
        openAiOptionsMock = new Mock<IOpenAiOptions>();
        documentService = new DocumentService(
            documentRepositoryMock.Object,
            documentValidatorMock.Object,
            mapperMock.Object,
            embeddingServiceMock.Object,
            searchEmbeddingServiceMock.Object,
            openAiOptionsMock.Object,
            TestLocalizer.Create<ApiMessages>());

    }

    [Fact]
    public async Task SaveDocumentAsync_WhenDocumentIsNull_ReturnsValidationErrorAsync()
    {
        var result = await documentService.SaveDocumentAsync(null, CancellationToken.None);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task SaveDocumentAsync_WhenDocumentIsInvalid_ReturnsValidationErrorAsync()
    {
        var document = new Document
        {
            Title = "",
            Body = ""
        };

        documentValidatorMock
            .Setup(v => v.ValidateAsync(document, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult([new FluentValidation.Results.ValidationFailure(nameof(Document.Title), "Title is required.")]));

        var result = await documentService.SaveDocumentAsync(document, CancellationToken.None);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task SaveDocumentAsync_WhenOpenAIOptionsIsInvalid_ReturnsValidationErrorAsync()
    {
        var document = new Document
        {
            Title = "Test title",
            Body = "Test body"
        };

        documentValidatorMock.Setup(v => v.ValidateAsync(document, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        embeddingServiceMock.Setup(e => e.GetTokenCount(It.IsAny<string>()))
            .Returns(100);

        documentRepositoryMock.Setup(r => r.IndexAsync(It.IsAny<SearchDocument>(), CancellationToken.None))
            .Returns(Task.CompletedTask);

        mapperMock.Setup(m => m.Map<SearchDocument>(document))
            .Returns(new SearchDocument
            {
                Id = Guid.NewGuid(),
                Title = document.Title,
                Body = document.Body
            });

        openAiOptionsMock.SetupGet(o => o.ApiKey).Returns(string.Empty);
        openAiOptionsMock.SetupGet(o => o.EmbeddingModel).Returns((string)null);

        var result = await documentService.SaveDocumentAsync(document, CancellationToken.None);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task SaveDocumentAsync_WhenDocumentIsValid_ReturnsSavedDocumentIdAsync()
    {
        var document = new Document
        {
            Title = "Test title",
            Body = "Test body"
        };

        documentValidatorMock.Setup(v => v.ValidateAsync(document, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        embeddingServiceMock.Setup(e => e.GetTokenCount(It.IsAny<string>()))
            .Returns(100);

        documentRepositoryMock.Setup(r => r.IndexAsync(It.IsAny<SearchDocument>(), CancellationToken.None))
            .Returns(Task.CompletedTask);

        mapperMock.Setup(m => m.Map<SearchDocument>(document))
            .Returns(new SearchDocument
            {
                Id = Guid.NewGuid(),
                Title = document.Title,
                Body = document.Body
            });

        openAiOptionsMock.SetupGet(o => o.ApiKey).Returns("test-api-key");
        openAiOptionsMock.SetupGet(o => o.EmbeddingModel).Returns("test-embedding-model");

        var result = await documentService.SaveDocumentAsync(document, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result);
        Assert.IsType<Guid>(result.Value);
        Assert.NotEqual(Guid.Empty, result.Value);
        documentRepositoryMock.Verify(r => r.IndexAsync(It.IsAny<SearchDocument>(), CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData("", 5)]
    [InlineData("Valid search text", 0)]
    [InlineData("Valid search text", 101)]
    public async Task SearchDocumentsAsync_WhenSearchParamsInvalid_ReturnsValidationErrorAsync(string searchText, int limit)
    {
        var result = await documentService.SearchDocumentsAsync(searchText, CancellationToken.None, limit);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task SearchDocumentsAsync_WhenSearchParamsIsValidAndSearchFulltext_ReturnsDocumentAsync()
    {
        var searchText = "Valid search text";
        var searchLimit = 5;

        documentRepositoryMock.Setup(r => r.SearchAsync(searchText, searchLimit, SearchMode.FullText, CancellationToken.None, It.IsAny<float[]>()))
            .ReturnsAsync(
            [
                new() {
                    Id = Guid.NewGuid(),
                    Title = "Test title 1",
                    Body = "Test body 1"
                },
                new() {
                    Id = Guid.NewGuid(),
                    Title = "Test title 2",
                    Body = "Test body 2"
                }
            ]);

        mapperMock.Setup(m => m.Map<List<Document>>(It.IsAny<IReadOnlyList<SearchDocument>>()))
            .Returns((IReadOnlyList<SearchDocument> docs) => [.. docs.Select(doc => new Document
            {
                Id = doc.Id,
                Title = doc.Title,
                Body = doc.Body
            })]);

        var result = await documentService.SearchDocumentsAsync(searchText, CancellationToken.None, searchLimit);

        Assert.Equal(2, result.Value.Count);
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
    }


    [Theory]
    [InlineData("Valid search text", 5, SearchMode.Hybrid)]
    [InlineData("Valid search text", 10, SearchMode.Semantic)]
    public async Task SearchDocumentsAsync_WhenSearchParamsIsValidAndSearchNotFulltext_ReturnsDocumentAsync(string searchText, int searchLimit, SearchMode searchMode)
    {
        embeddingServiceMock.Setup(e => e.GetTokenCount(It.IsAny<string>()))
            .Returns(100);

        searchEmbeddingServiceMock.Setup(e => e.GetSearchEmbeddingAsync(searchText, CancellationToken.None))
            .ReturnsAsync((ApplicationResult<float[]>)new float[] { 0.1f, 0.2f, 0.3f });

        documentRepositoryMock.Setup(r => r.SearchAsync(searchText, searchLimit, searchMode, CancellationToken.None, It.IsAny<float[]>()))
            .ReturnsAsync(
            [
                new() {
                    Id = Guid.NewGuid(),
                    Title = "Test title 1",
                    Body = "Test body 1"
                },
                new() {
                    Id = Guid.NewGuid(),
                    Title = "Test title 2",
                    Body = "Test body 2"
                }
            ]);

        openAiOptionsMock.SetupGet(o => o.ApiKey).Returns("test-api-key");
        openAiOptionsMock.SetupGet(o => o.EmbeddingModel).Returns("test-embedding-model");

        mapperMock.Setup(m => m.Map<List<Document>>(It.IsAny<IReadOnlyList<SearchDocument>>()))
            .Returns((IReadOnlyList<SearchDocument> docs) => [.. docs.Select(doc => new Document
            {
                Id = doc.Id,
                Title = doc.Title,
                Body = doc.Body
            })]);

        var result = await documentService.SearchDocumentsAsync(searchText, CancellationToken.None, searchLimit, searchMode);

        Assert.Equal(2, result.Value.Count);
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
    }
}
