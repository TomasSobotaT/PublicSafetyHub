using PublicSafetyHub.Localization.Server.Auth;
using Moq;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Auth")]
public class WebSessionServiceTests
{
    private readonly Mock<IOpenIddictAuthorizationManager> authorizationManagerMock;
    private readonly Mock<IWebSessionRepository> webSessionRepositoryMock;
    private readonly Mock<IOpenIddictTokenManager> tokenManagerMock;
    private readonly Mock<IUnitOfWork> unitOfWorkMock;
    private readonly WebSessionService webSessionService;

    public WebSessionServiceTests()
    {
        authorizationManagerMock = new Mock<IOpenIddictAuthorizationManager>();
        webSessionRepositoryMock = new Mock<IWebSessionRepository>();
        tokenManagerMock = new Mock<IOpenIddictTokenManager>();
        unitOfWorkMock = new Mock<IUnitOfWork>();
        webSessionService = new WebSessionService(
            authorizationManagerMock.Object,
            webSessionRepositoryMock.Object,
            tokenManagerMock.Object,
            unitOfWorkMock.Object,
            TestLocalizer.Create<AuthMessages>());
    }

    [Fact]
    public async Task CreateWebSession_WhenCalled_ReturnSessionIdAsync()
    {
        var authorizationId = "authorizationId";
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(30);
        var protectedRefreshToken = "protectedRefreshToken";

        var sessionId = await webSessionService.CreateWebSessionAsync(protectedRefreshToken, authorizationId, expiresAt);

        webSessionRepositoryMock.Verify(x => x.AddAsync(It.Is<WebSessionEntity>(s => s.SessionIdHash != sessionId && s.AuthorizationId == authorizationId)), Times.Once);
        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task StartRefreshWebSession_WhenValidSessionId_ReturnsProtectedRefreshTokenAsync()
    {
        var sessionId = "validSessionId";

        webSessionRepositoryMock.Setup(x => x.GetBySessionIdHashForUpdateAsync(It.IsAny<string>()))
            .ReturnsAsync(new WebSessionEntity
            {
                SessionIdHash = "sessionIdHash",
                ProtectedRefreshToken = "protectedRefreshToken",
                AuthorizationId = "authorizationId",
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(30).UtcDateTime
            });

        var result = await webSessionService.StartRefreshWebSessionAsync(sessionId);

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.RollbackTransactionAsync(), Times.Never);
        Assert.Equal("protectedRefreshToken", result);
    }

    [Fact]
    public async Task StartRefreshWebSession_WhenInvalidExpiesAt_ReturnsNullAsync()
    {
        var sessionId = "validSessionId";

        webSessionRepositoryMock.Setup(x => x.GetBySessionIdHashForUpdateAsync(It.IsAny<string>()))
            .ReturnsAsync(new WebSessionEntity
            {
                SessionIdHash = "sessionIdHash",
                ProtectedRefreshToken = "protectedRefreshToken",
                AuthorizationId = "authorizationId",
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-30).UtcDateTime
            });

        var result = await webSessionService.StartRefreshWebSessionAsync(sessionId);

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.RollbackTransactionAsync(), Times.Once);
        Assert.Null(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task StartRefreshWebSession_WhenInvalidSessionId_ReturnsNullAsync(string sessionId)
    {
        var result = await webSessionService.StartRefreshWebSessionAsync(sessionId);

        Assert.Null(result);
        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CompleteRefreshWebSession_WhenCalled_ReturnTrueAsync()
    {
        var authorizationId = "authorizationId";

        var refreshingSessionEntity = new WebSessionEntity
        {
            AuthorizationId = authorizationId,
            SessionIdHash = "sessionIdHash",
            ProtectedRefreshToken = "oldProtectedRefreshToken",
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        };

        webSessionRepositoryMock
            .Setup(x => x.GetBySessionIdHashForUpdateAsync(It.IsAny<string>()))
            .ReturnsAsync(refreshingSessionEntity);

        await webSessionService.StartRefreshWebSessionAsync("validSessionId");

        var newToken = "newProtectedRefreshToken";
        var newExpiresAt = DateTimeOffset.UtcNow.AddMinutes(60);

        var result = await webSessionService.CompleteRefreshWebSessionAsync(newToken, authorizationId, newExpiresAt);

        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Once);
        Assert.Equal(newToken, refreshingSessionEntity.ProtectedRefreshToken);
        Assert.True(result);
    }

    [Fact]
    public async Task CompleteRefreshWebSession_WhenRefreshingSessionEntityIsNull_ReturnFalseAsync()
    {
        var authorizationId = "authorizationId";

        webSessionRepositoryMock
            .Setup(x => x.GetBySessionIdHashForUpdateAsync(It.IsAny<string>()))
            .ReturnsAsync((WebSessionEntity)null);

        await webSessionService.StartRefreshWebSessionAsync("validSessionId");

        var newToken = "newProtectedRefreshToken";
        var newExpiresAt = DateTimeOffset.UtcNow.AddMinutes(60);

        var result = await webSessionService.CompleteRefreshWebSessionAsync(newToken, authorizationId, newExpiresAt);

        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Never);
        Assert.False(result);
    }

    [Fact]
    public async Task CancelRefreshWebSession_WhenCalled_RollsBackTransactionAsync()
    {
        var authorizationId = "authorizationId";

        var refreshingSessionEntity = new WebSessionEntity
        {
            AuthorizationId = authorizationId,
            SessionIdHash = "sessionIdHash",
            ProtectedRefreshToken = "oldProtectedRefreshToken",
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        };

        webSessionRepositoryMock
            .Setup(x => x.GetBySessionIdHashForUpdateAsync(It.IsAny<string>()))
            .ReturnsAsync(refreshingSessionEntity);

        await webSessionService.StartRefreshWebSessionAsync("validSessionId");
        await webSessionService.CancelRefreshWebSessionAsync();

        unitOfWorkMock.Verify(x => x.RollbackTransactionAsync(), Times.Once);
    }

    [Fact]
    public async Task LogoutWebSession_WhenCalled_DeleteSessionAsync()
    {
        var sessionId = "validSessionId";

        webSessionRepositoryMock.Setup(x => x.GetBySessionIdHashForUpdateAsync(It.IsAny<string>()))
            .ReturnsAsync(new WebSessionEntity
            {
                SessionIdHash = "sessionIdHash",
                ProtectedRefreshToken = "protectedRefreshToken",
                AuthorizationId = "authorizationId",
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(30).UtcDateTime
            });

        authorizationManagerMock.Setup(x => x.FindByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new object());

        authorizationManagerMock.Setup(x => x.TryRevokeAsync(It.IsAny<object>()))
            .ReturnsAsync(true);

        var result = await webSessionService.LogoutWebSessionAsync(sessionId);

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Once);
        webSessionRepositoryMock.Verify(x => x.Delete(It.IsAny<WebSessionEntity>()), Times.Once);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task LogoutWebSession_WhenWebSessionNull_RollbackTransactionAsync()
    {
        var sessionId = "validSessionId";

        webSessionRepositoryMock.Setup(x => x.GetBySessionIdHashForUpdateAsync(It.IsAny<string>()))
            .ReturnsAsync((WebSessionEntity)null);

        authorizationManagerMock.Setup(x => x.FindByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new object());

        authorizationManagerMock.Setup(x => x.TryRevokeAsync(It.IsAny<object>()))
            .ReturnsAsync(true);

        var result = await webSessionService.LogoutWebSessionAsync(sessionId);

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Never);
        unitOfWorkMock.Verify(x => x.RollbackTransactionAsync(), Times.Once);
        webSessionRepositoryMock.Verify(x => x.Delete(It.IsAny<WebSessionEntity>()), Times.Never);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task LogoutWebSession_WhenRevokeFailed_RollbackTransactionAndReturnFailureAsync()
    {
        var sessionId = "validSessionId";

        webSessionRepositoryMock.Setup(x => x.GetBySessionIdHashForUpdateAsync(It.IsAny<string>()))
            .ReturnsAsync(new WebSessionEntity
            {
                SessionIdHash = "sessionIdHash",
                ProtectedRefreshToken = "protectedRefreshToken",
                AuthorizationId = "authorizationId",
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(30).UtcDateTime
            });

        authorizationManagerMock.Setup(x => x.FindByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new object());

        authorizationManagerMock.Setup(x => x.TryRevokeAsync(It.IsAny<object>()))
            .ReturnsAsync(false);

        var result = await webSessionService.LogoutWebSessionAsync(sessionId);

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Never);
        unitOfWorkMock.Verify(x => x.RollbackTransactionAsync(), Times.Once);
        webSessionRepositoryMock.Verify(x => x.Delete(It.IsAny<WebSessionEntity>()), Times.Never);

        Assert.False(result.IsSuccess);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task LogoutWebSession_WhenSessionIdInvalid_RollbackTransactionAndReturnSuccessAsync(string sessionId)
    {
        var result = await webSessionService.LogoutWebSessionAsync(sessionId);

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Never);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Never);
        unitOfWorkMock.Verify(x => x.RollbackTransactionAsync(), Times.Never);
        webSessionRepositoryMock.Verify(x => x.GetBySessionIdHashForUpdateAsync(It.IsAny<string>()), Times.Never);
        webSessionRepositoryMock.Verify(x => x.Delete(It.IsAny<WebSessionEntity>()), Times.Never);

        Assert.True(result.IsSuccess);
    }
}
