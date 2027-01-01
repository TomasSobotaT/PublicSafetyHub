using Microsoft.Extensions.AI;
using Microsoft.ML.Tokenizers;
using Moq;
using PublicSafetyHub.AI.Services;
using PublicSafetyHub.Core.Constants;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "AI")]
public class EmbeddingServiceTests
{
    private readonly Mock<IEmbeddingGenerator<string, Embedding<float>>> embeddingGeneratorMock;
    private readonly Mock<Tokenizer> tokenizerMock;
    private readonly EmbeddingService embeddingService;

    public EmbeddingServiceTests()
    {
        embeddingGeneratorMock = new Mock<IEmbeddingGenerator<string, Embedding<float>>>();
        tokenizerMock = new Mock<Tokenizer>();
        embeddingService = new EmbeddingService(
            new Lazy<IEmbeddingGenerator<string, Embedding<float>>>(() => embeddingGeneratorMock.Object),
            new Lazy<Tokenizer>(() => tokenizerMock.Object));
    }

    [Fact]
    public async Task GenerateAsync_WhenBatchContainsDuplicateTexts_SendsOnlyUniqueTextsAndMapsAllIdsAsync()
    {
        var vector1 = CreateValidVector(0.1f);
        var vector2 = CreateValidVector(0.2f);

        var input = new Dictionary<int, string>
        {
            [1] = "Same text",
            [2] = "Same text",
            [3] = "Different text"
        };

        embeddingGeneratorMock
            .Setup(x => x.GenerateAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<EmbeddingGenerationOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GeneratedEmbeddings<Embedding<float>>(
            [
                new Embedding<float>(vector1),
                new Embedding<float>(vector2)
            ]));

        var result = await embeddingService.GenerateAsync(input);

        embeddingGeneratorMock.Verify(
            x => x.GenerateAsync(
                It.Is<IEnumerable<string>>(texts => texts.Count() == 2),
                It.IsAny<EmbeddingGenerationOptions>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.Equal(3, result.Count);
        Assert.Equal(vector1, result[1]);
        Assert.Equal(vector1, result[2]);
        Assert.Equal(vector2, result[3]);
    }

    [Fact]
    public async Task GenerateAsync_WhenBatchExceedsMaxBatchSize_ThrowsArgumentOutOfRangeExceptionAsync()
    {
        var oversizedInput = Enumerable.Range(1, EmbeddingConstants.MaxBatchSize + 1)
            .ToDictionary(id => id, id => $"Article {id}");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => embeddingService.GenerateAsync(oversizedInput));
    }

    [Fact]
    public async Task GenerateAsync_WhenProviderReturnsWrongDimensions_ThrowsInvalidOperationExceptionAsync()
    {
        var invalidLengthVector = new float[10];

        embeddingGeneratorMock
            .Setup(x => x.GenerateAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<EmbeddingGenerationOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GeneratedEmbeddings<Embedding<float>>([new Embedding<float>(invalidLengthVector)]));

        await Assert.ThrowsAsync<InvalidOperationException>(() => embeddingService.GenerateAsync("Sample query", CancellationToken.None));
    }

    [Fact]
    public async Task GenerateAsync_WhenProviderReturnsNonFiniteValues_ThrowsInvalidOperationExceptionAsync()
    {
        var nanVector = CreateValidVector(0.1f);
        nanVector[0] = float.NaN;

        embeddingGeneratorMock
            .Setup(x => x.GenerateAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<EmbeddingGenerationOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GeneratedEmbeddings<Embedding<float>>([new Embedding<float>(nanVector)]));

        await Assert.ThrowsAsync<InvalidOperationException>(() => embeddingService.GenerateAsync("Sample query", CancellationToken.None));
    }

    private static float[] CreateValidVector(float fillValue)
    {
        var vector = new float[EmbeddingConstants.Dimensions];
        Array.Fill(vector, fillValue);
        return vector;
    }
}
