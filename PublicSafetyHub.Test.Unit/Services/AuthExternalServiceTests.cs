using Microsoft.AspNetCore.Identity;
using Moq;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Localization.Server.Auth;
using PublicSafetyHub.Models.Auth.Requests;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Auth")]
public sealed class AuthExternalServiceTests
{
    private readonly Mock<UserManager<UserEntity>> userManagerMock;
    private readonly Mock<IUserRepository> userRepositoryMock;
    private readonly Mock<IUnitOfWork> unitOfWorkMock;
    private readonly Mock<IAuthTransactionService> authTransactionServiceMock;
    private readonly Mock<IAuthExternalTransactionService> authExternalTransactionServiceMock;
    private readonly AuthExternalService authExternalService;

    public AuthExternalServiceTests()
    {
        var userStoreMock = new Mock<IUserStore<UserEntity>>();

        userManagerMock = new Mock<UserManager<UserEntity>>(userStoreMock.Object, null, null, null, null, null, null, null, null);
        userRepositoryMock = new Mock<IUserRepository>();
        unitOfWorkMock = new Mock<IUnitOfWork>();
        authTransactionServiceMock = new Mock<IAuthTransactionService>();
        authExternalTransactionServiceMock = new Mock<IAuthExternalTransactionService>();

        authExternalService = new AuthExternalService(
            userManagerMock.Object,
            userRepositoryMock.Object,
            unitOfWorkMock.Object,
            authTransactionServiceMock.Object,
            authExternalTransactionServiceMock.Object,
            Mock.Of<IEmailService>(),
            TestLocalizer.Create<AuthMessages>());
    }

    [Fact]
    public void StartExternalLogin_WhenProviderAndTransactionAreValid_ReturnsTicket()
    {
        var originalRequest = new OpenIddictRequest { ClientId = "public-safety-hub-web" };
        var expectedTicket = new ExternalAuthTransactionTicket { TransactionId = "ext-tx", Flow = "flow-1" };

        authTransactionServiceMock.Setup(x => x.TryConsumeTransaction("local-tx", out originalRequest)).Returns(true);
        authExternalTransactionServiceMock
            .Setup(x => x.CreateTransaction(originalRequest, AuthTransactionPurpose.ExternalLogin, "Google"))
            .Returns(expectedTicket);

        var result = authExternalService.StartExternalLogin("local-tx", "Google");

        Assert.True(result.IsSuccess);
        Assert.Equal("ext-tx", result.Value.TransactionId);
        Assert.Equal("flow-1", result.Value.Flow);
    }

    [Fact]
    public void StartExternalLogin_WhenProviderIsUnknown_ReturnsValidationError()
    {
        var result = authExternalService.StartExternalLogin("local-tx", "UnknownProvider");

        authTransactionServiceMock.Verify(x => x.TryConsumeTransaction(It.IsAny<string>(), out It.Ref<OpenIddictRequest>.IsAny), Times.Never);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task HandleExternalCallbackAsync_WhenLinkedUserIsActive_ReturnsReadyToAuthorizeAsync()
    {
        var user = new UserEntity { Id = 1, Email = "user@gmail.com", EmailConfirmed = true };

        userRepositoryMock.Setup(x => x.GetUserByExternalLoginAsync("Google", "sub-1")).ReturnsAsync(user);
        userManagerMock.Setup(x => x.IsLockedOutAsync(user)).ReturnsAsync(false);
        userManagerMock.Setup(x => x.GetSecurityStampAsync(user)).ReturnsAsync("stamp-1");
        authExternalTransactionServiceMock
            .Setup(x => x.TryCompleteCallback("tx-1", "flow-1", "Google", 1, "stamp-1"))
            .Returns(true);

        var result = await authExternalService.HandleExternalCallbackAsync(new ExternalCallbackData
        {
            TransactionId = "tx-1",
            Flow = "flow-1",
            Provider = "Google",
            ProviderKey = "sub-1",
            Email = "user@gmail.com",
            EmailVerified = true
        });

        Assert.Equal(ExternalCallbackResult.ReadyToAuthorize, result);
    }

    [Fact]
    public async Task HandleExternalCallbackAsync_WhenLinkedUserIsBlocked_ReturnsUnavailableAccountAsync()
    {
        var user = new UserEntity { Id = 1, Email = "user@gmail.com", EmailConfirmed = true, IsBlocked = true };

        userRepositoryMock.Setup(x => x.GetUserByExternalLoginAsync("Google", "sub-1")).ReturnsAsync(user);

        var result = await authExternalService.HandleExternalCallbackAsync(new ExternalCallbackData
        {
            TransactionId = "tx-1",
            Flow = "flow-1",
            Provider = "Google",
            ProviderKey = "sub-1",
            Email = "user@gmail.com",
            EmailVerified = true
        });

        authExternalTransactionServiceMock.Verify(x => x.TryRemoveTransaction("tx-1", "flow-1"), Times.Once);
        Assert.Equal(ExternalCallbackResult.UnavailableAccount, result);
    }

    [Fact]
    public async Task HandleExternalCallbackAsync_WhenNewGmailUser_CreatesUserAndReturnsReadyToAuthorizeAsync()
    {
        userRepositoryMock.Setup(x => x.GetUserByExternalLoginAsync("Google", "sub-new")).ReturnsAsync((UserEntity)null);
        userRepositoryMock.Setup(x => x.ExternalLoginExistsAsync("Google", "sub-new")).ReturnsAsync(false);
        userManagerMock.Setup(x => x.NormalizeEmail("new@gmail.com")).Returns("NEW@GMAIL.COM");
        userRepositoryMock.Setup(x => x.GetUserByEmailAsync("NEW@GMAIL.COM", true)).ReturnsAsync((UserEntity)null);
        userManagerMock.Setup(x => x.CreateAsync(It.IsAny<UserEntity>())).ReturnsAsync(IdentityResult.Success);
        userManagerMock.Setup(x => x.AddLoginAsync(It.IsAny<UserEntity>(), It.IsAny<UserLoginInfo>())).ReturnsAsync(IdentityResult.Success);
        userManagerMock.Setup(x => x.GetSecurityStampAsync(It.IsAny<UserEntity>())).ReturnsAsync("stamp-new");
        authExternalTransactionServiceMock
            .Setup(x => x.TryBeginAccountCreation("tx-1", "flow-1", "Google", ExternalAuthTransactionPhase.WaitingForProvider))
            .Returns(true);
        authExternalTransactionServiceMock
            .Setup(x => x.TryFinishAccountCreation("tx-1", "flow-1", It.IsAny<int>(), "stamp-new"))
            .Returns(true);

        var result = await authExternalService.HandleExternalCallbackAsync(new ExternalCallbackData
        {
            TransactionId = "tx-1",
            Flow = "flow-1",
            Provider = "Google",
            ProviderKey = "sub-new",
            Email = "new@gmail.com",
            EmailVerified = true
        });

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Once);
        userManagerMock.Verify(x => x.CreateAsync(It.Is<UserEntity>(u => u.Email == "new@gmail.com" && u.EmailConfirmed)), Times.Once);
        userManagerMock.Verify(x => x.AddLoginAsync(It.IsAny<UserEntity>(), It.Is<UserLoginInfo>(l => l.LoginProvider == "Google" && l.ProviderKey == "sub-new")), Times.Once);
        Assert.Equal(ExternalCallbackResult.ReadyToAuthorize, result);
    }

    [Fact]
    public async Task HandleExternalCallbackAsync_WhenNewGmailMatchesExistingActiveUser_AutoLinksAndReturnsReadyToAuthorizeAsync()
    {
        var existingUser = new UserEntity { Id = 42, Email = "existing@gmail.com", EmailConfirmed = true };

        userRepositoryMock.Setup(x => x.GetUserByExternalLoginAsync("Google", "sub-new")).ReturnsAsync((UserEntity)null);
        userRepositoryMock.Setup(x => x.ExternalLoginExistsAsync("Google", "sub-new")).ReturnsAsync(false);
        authExternalTransactionServiceMock
            .Setup(x => x.TryBeginAccountCreation("tx-1", "flow-1", "Google", ExternalAuthTransactionPhase.WaitingForProvider))
            .Returns(true);
        userManagerMock.Setup(x => x.NormalizeEmail("existing@gmail.com")).Returns("EXISTING@GMAIL.COM");
        userRepositoryMock.Setup(x => x.GetUserByEmailAsync("EXISTING@GMAIL.COM", true)).ReturnsAsync(existingUser);
        userManagerMock.Setup(x => x.IsLockedOutAsync(existingUser)).ReturnsAsync(false);
        userManagerMock.Setup(x => x.IsInRoleAsync(existingUser, nameof(UserRole.Admin))).ReturnsAsync(false);
        userManagerMock.Setup(x => x.AddLoginAsync(existingUser, It.IsAny<UserLoginInfo>())).ReturnsAsync(IdentityResult.Success);
        userManagerMock.Setup(x => x.GetSecurityStampAsync(existingUser)).ReturnsAsync("stamp-42");
        authExternalTransactionServiceMock
            .Setup(x => x.TryFinishAccountCreation("tx-1", "flow-1", 42, "stamp-42"))
            .Returns(true);

        var result = await authExternalService.HandleExternalCallbackAsync(new ExternalCallbackData
        {
            TransactionId = "tx-1",
            Flow = "flow-1",
            Provider = "Google",
            ProviderKey = "sub-new",
            Email = "existing@gmail.com",
            EmailVerified = true
        });

        userManagerMock.Verify(x => x.CreateAsync(It.IsAny<UserEntity>()), Times.Never);
        userManagerMock.Verify(x => x.AddLoginAsync(existingUser, It.Is<UserLoginInfo>(l => l.LoginProvider == "Google" && l.ProviderKey == "sub-new")), Times.Once);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Once);
        Assert.Equal(ExternalCallbackResult.ReadyToAuthorize, result);
    }

    [Fact]
    public async Task HandleExternalCallbackAsync_WhenNewGmailMatchesExistingAdminUser_DoesNotAutoLinkAsync()
    {
        var adminUser = new UserEntity { Id = 7, Email = "existing@gmail.com", EmailConfirmed = true };

        userRepositoryMock.Setup(x => x.GetUserByExternalLoginAsync("Google", "sub-new")).ReturnsAsync((UserEntity)null);
        userRepositoryMock.Setup(x => x.ExternalLoginExistsAsync("Google", "sub-new")).ReturnsAsync(false);
        authExternalTransactionServiceMock
            .Setup(x => x.TryBeginAccountCreation("tx-1", "flow-1", "Google", ExternalAuthTransactionPhase.WaitingForProvider))
            .Returns(true);
        userManagerMock.Setup(x => x.NormalizeEmail("existing@gmail.com")).Returns("EXISTING@GMAIL.COM");
        userRepositoryMock.Setup(x => x.GetUserByEmailAsync("EXISTING@GMAIL.COM", true)).ReturnsAsync(adminUser);
        userManagerMock.Setup(x => x.IsLockedOutAsync(adminUser)).ReturnsAsync(false);
        userManagerMock.Setup(x => x.IsInRoleAsync(adminUser, nameof(UserRole.Admin))).ReturnsAsync(true);

        var result = await authExternalService.HandleExternalCallbackAsync(new ExternalCallbackData
        {
            TransactionId = "tx-1",
            Flow = "flow-1",
            Provider = "Google",
            ProviderKey = "sub-new",
            Email = "existing@gmail.com",
            EmailVerified = true
        });

        userManagerMock.Verify(x => x.CreateAsync(It.IsAny<UserEntity>()), Times.Never);
        userManagerMock.Verify(x => x.AddLoginAsync(It.IsAny<UserEntity>(), It.IsAny<UserLoginInfo>()), Times.Never);
        authExternalTransactionServiceMock.Verify(x => x.TryRemoveTransaction("tx-1", "flow-1"), Times.Once);
        Assert.Equal(ExternalCallbackResult.UnavailableAccount, result);
    }

    [Fact]
    public async Task HandleExternalCallbackAsync_WhenNewNonGmailWithoutHostedDomain_MovesToRegistrationConsentAsync()
    {
        userRepositoryMock.Setup(x => x.GetUserByExternalLoginAsync("Google", "sub-seznam")).ReturnsAsync((UserEntity)null);
        userRepositoryMock.Setup(x => x.ExternalLoginExistsAsync("Google", "sub-seznam")).ReturnsAsync(false);
        authExternalTransactionServiceMock
            .Setup(x => x.TryMoveToRegistrationConsent(It.Is<ExternalCallbackData>(data =>
                data.TransactionId == "tx-1" && data.Flow == "flow-1" && data.Provider == "Google" &&
                data.ProviderKey == "sub-seznam" && data.Email == "user@seznam.cz" && data.EmailVerified && data.HostedDomain == null)))
            .Returns(true);

        var result = await authExternalService.HandleExternalCallbackAsync(new ExternalCallbackData
        {
            TransactionId = "tx-1",
            Flow = "flow-1",
            Provider = "Google",
            ProviderKey = "sub-seznam",
            Email = "user@seznam.cz",
            EmailVerified = true
        });

        userManagerMock.Verify(x => x.CreateAsync(It.IsAny<UserEntity>()), Times.Never);
        Assert.Equal(ExternalCallbackResult.RegistrationRequired, result);
    }

    [Fact]
    public void GetExternalRegistration_WhenNonGmailWithoutHostedDomain_RequiresEmailVerification()
    {
        var registration = new ExternalRegistrationInfo
        {
            Provider = "Google",
            ProviderKey = "sub-seznam",
            Email = "user@seznam.cz",
            EmailVerified = true,
            HostedDomain = null
        };
        authExternalTransactionServiceMock.Setup(x => x.TryGetRegistration("tx-1", "flow-1", out registration)).Returns(true);

        var result = authExternalService.GetExternalRegistration("tx-1", "flow-1");

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.EmailVerificationRequired);
        Assert.Equal("user@seznam.cz", result.Value.Email);
    }

    [Fact]
    public async Task CompleteExternalRegistrationAsync_WhenEmailIsChanged_ReturnsValidationErrorAsync()
    {
        var registration = new ExternalRegistrationInfo
        {
            Provider = "Google",
            ProviderKey = "sub-1",
            Email = "user@gmail.com",
            EmailVerified = true
        };
        authExternalTransactionServiceMock.Setup(x => x.TryGetRegistration("tx-1", "flow-1", out registration)).Returns(true);

        var result = await authExternalService.CompleteExternalRegistrationAsync("tx-1", new CompleteExternalRegistrationRequest
        {
            Flow = "flow-1",
            Email = "other@gmail.com"
        });

        userManagerMock.Verify(x => x.CreateAsync(It.IsAny<UserEntity>()), Times.Never);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task HandleExternalCallbackAsync_WhenTransactionClaimFails_DoesNotCreateUserAsync()
    {
        userRepositoryMock.Setup(x => x.GetUserByExternalLoginAsync("Google", "sub-new")).ReturnsAsync((UserEntity)null);
        userRepositoryMock.Setup(x => x.ExternalLoginExistsAsync("Google", "sub-new")).ReturnsAsync(false);
        authExternalTransactionServiceMock
            .Setup(x => x.TryBeginAccountCreation("tx-1", "flow-1", "Google", ExternalAuthTransactionPhase.WaitingForProvider))
            .Returns(false);

        var result = await authExternalService.HandleExternalCallbackAsync(new ExternalCallbackData
        {
            TransactionId = "tx-1",
            Flow = "flow-1",
            Provider = "Google",
            ProviderKey = "sub-new",
            Email = "new@gmail.com",
            EmailVerified = true
        });

        userManagerMock.Verify(x => x.CreateAsync(It.IsAny<UserEntity>()), Times.Never);
        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Never);
        Assert.Equal(ExternalCallbackResult.InvalidTransaction, result);
    }
}
