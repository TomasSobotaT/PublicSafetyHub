using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services;
using Xunit;

namespace PublicSafetyHub.Tests.Services;

public class AuthTransactionServiceTests
{
    [Fact]
    public void ConsumeTransaction_PreservesAuthorizationParameters_AndCannotBeReused()
    {
        var service = new AuthTransactionService();
        var request = new OpenIddictRequest
        {
            ClientId = "client",
            RedirectUri = "https://example.test/callback",
            Scope = "openid public-safety-hub-api",
            State = "state",
            Nonce = "nonce",
            CodeChallenge = "challenge",
            CodeChallengeMethod = "S256"
        };

        var id = service.CreateTransaction(request);

        Assert.True(service.TryConsumeTransaction(id, out var restored));
        Assert.Equal(request.ClientId, restored.ClientId);
        Assert.Equal(request.RedirectUri, restored.RedirectUri);
        Assert.Equal(request.Scope, restored.Scope);
        Assert.Equal(request.State, restored.State);
        Assert.Equal(request.Nonce, restored.Nonce);
        Assert.Equal(request.CodeChallenge, restored.CodeChallenge);
        Assert.Equal(request.CodeChallengeMethod, restored.CodeChallengeMethod);
        Assert.False(service.TryConsumeTransaction(id, out _));
    }

    [Fact]
    public async Task ConsumeTransaction_ConcurrentRequests_OnlyOneSucceedsAsync()
    {
        var service = new AuthTransactionService();
        var id = service.CreateTransaction(new OpenIddictRequest { ClientId = "client" });

        var attempts = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(index => Task.Run(() => service.TryConsumeTransaction(id, out _))));

        Assert.Single(attempts, success => success);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid")]
    public void ConsumeTransaction_InvalidId_IsRejected(string id)
    {
        var service = new AuthTransactionService();

        Assert.False(service.TryConsumeTransaction(id, out _));
    }
}
