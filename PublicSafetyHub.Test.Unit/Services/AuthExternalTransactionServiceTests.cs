using OpenIddict.Abstractions;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Core.Enums;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Auth")]
public class AuthExternalTransactionServiceTests
{
    private readonly AuthExternalTransactionService authExternalTransactionService;

    public AuthExternalTransactionServiceTests()
    {
        authExternalTransactionService = new AuthExternalTransactionService();
    }

    [Fact]
    public void CreateCompleteAndConsume_WhenTransactionIsValid_RestoresParametersAndUser()
    {
        var originalRequest = new OpenIddictRequest
        {
            ClientId = "public-safety-hub-web",
            RedirectUri = "https://localhost:7102/authentication/login-callback",
            State = "state-123",
            CodeChallenge = "challenge-abc"
        };

        var ticket = authExternalTransactionService.CreateTransaction(originalRequest, AuthTransactionPurpose.ExternalLogin, "Google");
        var completed = authExternalTransactionService.TryCompleteCallback(ticket.TransactionId, ticket.Flow, "Google", 7, "stamp-1");
        var callback = new ExternalCallbackData
        {
            TransactionId = ticket.TransactionId,
            Flow = ticket.Flow,
            Provider = "Google",
            ProviderKey = "sub-1"
        };
        var consumed = authExternalTransactionService.TryResumeExternalAuthorization(callback, out var restoredRequest, out var authorization);
        var secondConsume = authExternalTransactionService.TryResumeExternalAuthorization(callback, out _, out _);

        Assert.NotNull(ticket);
        Assert.Equal(43, ticket.TransactionId.Length);
        Assert.Equal(43, ticket.Flow.Length);
        Assert.True(completed);
        Assert.True(consumed);
        Assert.False(secondConsume);
        Assert.Equal(originalRequest.ClientId, restoredRequest.ClientId);
        Assert.Equal(originalRequest.RedirectUri, restoredRequest.RedirectUri);
        Assert.Equal(originalRequest.State, restoredRequest.State);
        Assert.Equal(7, authorization.UserId);
        Assert.Equal("stamp-1", authorization.SecurityStamp);
        Assert.Equal("Google", authorization.Provider);
    }

    [Fact]
    public void CreateTransaction_WhenPurposeIsLocalAuthorization_ReturnsNull()
    {
        var ticket = authExternalTransactionService.CreateTransaction(new OpenIddictRequest(), AuthTransactionPurpose.LocalAuthorization, "Google");

        Assert.Null(ticket);
    }

    [Fact]
    public void RegistrationFlow_WhenTransitionsAreValid_CompletesAuthorization()
    {
        var ticket = authExternalTransactionService.CreateTransaction(new OpenIddictRequest { ClientId = "public-safety-hub-web" }, AuthTransactionPurpose.ExternalLogin, "Google");

        var callback = new ExternalCallbackData
        {
            TransactionId = ticket.TransactionId,
            Flow = ticket.Flow,
            Provider = "Google",
            ProviderKey = "sub-1",
            Email = "user@seznam.cz",
            EmailVerified = true
        };
        var moved = authExternalTransactionService.TryMoveToRegistrationConsent(callback);
        var read = authExternalTransactionService.TryGetRegistration(ticket.TransactionId, ticket.Flow, out var registration);
        var completed = authExternalTransactionService.TryBeginAccountCreation(
            ticket.TransactionId, ticket.Flow, "Google", ExternalAuthTransactionPhase.WaitingForRegistrationConsent)
            && authExternalTransactionService.TryFinishAccountCreation(ticket.TransactionId, ticket.Flow, 42, "stamp-new");
        var consumed = authExternalTransactionService.TryResumeExternalAuthorization(callback, out _, out var authorization);

        Assert.True(moved);
        Assert.True(read);
        Assert.Equal("user@seznam.cz", registration.Email);
        Assert.Equal("sub-1", registration.ProviderKey);
        Assert.True(completed);
        Assert.True(consumed);
        Assert.Equal(42, authorization.UserId);
        Assert.Equal("stamp-new", authorization.SecurityStamp);
    }

    [Fact]
    public void TryCompleteCallback_WhenFlowOrProviderDoesNotMatch_ReturnsFalse()
    {
        var ticket = authExternalTransactionService.CreateTransaction(new OpenIddictRequest(), AuthTransactionPurpose.ExternalLogin, "Google");

        var wrongFlow = authExternalTransactionService.TryCompleteCallback(ticket.TransactionId, new string('a', 43), "Google", 1, "stamp-1");
        var wrongProvider = authExternalTransactionService.TryCompleteCallback(ticket.TransactionId, ticket.Flow, "Facebook", 1, "stamp-1");

        Assert.False(wrongFlow);
        Assert.False(wrongProvider);
    }

    [Fact]
    public void TryRemoveTransaction_WhenFlowMatches_RemovesTransaction()
    {
        var ticket = authExternalTransactionService.CreateTransaction(new OpenIddictRequest(), AuthTransactionPurpose.ExternalLogin, "Google");

        var wrongFlow = authExternalTransactionService.TryRemoveTransaction(ticket.TransactionId, new string('b', 43));
        var matchingFlow = authExternalTransactionService.TryRemoveTransaction(ticket.TransactionId, ticket.Flow);
        var secondRemove = authExternalTransactionService.TryRemoveTransaction(ticket.TransactionId, ticket.Flow);

        Assert.False(wrongFlow);
        Assert.True(matchingFlow);
        Assert.False(secondRemove);
    }

    [Fact]
    public void CreateTransaction_WhenCapacityIsReached_ReturnsNull()
    {
        var request = new OpenIddictRequest { ClientId = "public-safety-hub-web" };

        for (var i = 0; i < 4096; i++)
        {
            Assert.NotNull(authExternalTransactionService.CreateTransaction(request, AuthTransactionPurpose.ExternalLogin, "Google"));
        }

        Assert.Null(authExternalTransactionService.CreateTransaction(request, AuthTransactionPurpose.ExternalLogin, "Google"));
    }
}
