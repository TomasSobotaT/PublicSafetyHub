using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Auth")]
public class AuthTransactionServiceTests
{
    private readonly AuthTransactionService authTransactionService;

    public AuthTransactionServiceTests()
    {
        authTransactionService = new AuthTransactionService();
    }

    [Fact]
    public void CreateAndConsumeTransaction_WhenTransactionIsValid_RestoresAllParameters()
    {
        var originalRequest = new OpenIddictRequest
        {
            ClientId = "public-safety-hub-web",
            RedirectUri = "https://localhost:7102/authentication/login-callback",
            State = "state-123",
            CodeChallenge = "challenge-abc"
        };

        var transactionId = authTransactionService.CreateTransaction(originalRequest);
        var consumed = authTransactionService.TryConsumeTransaction(transactionId, out var restoredRequest);

        Assert.NotNull(transactionId);
        Assert.Equal(43, transactionId.Length);
        Assert.True(consumed);
        Assert.NotNull(restoredRequest);
        Assert.Equal(originalRequest.ClientId, restoredRequest.ClientId);
        Assert.Equal(originalRequest.RedirectUri, restoredRequest.RedirectUri);
        Assert.Equal(originalRequest.State, restoredRequest.State);
        Assert.Equal(originalRequest.CodeChallenge, restoredRequest.CodeChallenge);
    }

    [Fact]
    public void TryConsumeTransaction_WhenConsumedTwice_ReturnsFalseOnSecondAttempt()
    {
        var transactionId = authTransactionService.CreateTransaction(new OpenIddictRequest
        {
            ClientId = "public-safety-hub-web"
        });

        var firstAttempt = authTransactionService.TryConsumeTransaction(transactionId, out _);
        var secondAttempt = authTransactionService.TryConsumeTransaction(transactionId, out var secondRequest);

        Assert.True(firstAttempt);
        Assert.False(secondAttempt);
        Assert.Null(secondRequest);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("short-id")]
    [InlineData("1234567890123456789012345678901234567890123")]
    public void TryConsumeTransaction_WhenIdIsInvalidOrUnknown_ReturnsFalse(string invalidId)
    {
        var consumed = authTransactionService.TryConsumeTransaction(invalidId, out var restoredRequest);

        Assert.False(consumed);
        Assert.Null(restoredRequest);
    }

    [Fact]
    public void CreateTransaction_WhenCapacityIsReached_ReturnsNull()
    {
        var request = new OpenIddictRequest { ClientId = "public-safety-hub-web" };

        for (var i = 0; i < 4096; i++)
        {
            Assert.NotNull(authTransactionService.CreateTransaction(request));
        }

        var overflowTransactionId = authTransactionService.CreateTransaction(request);

        Assert.Null(overflowTransactionId);
    }
}
