using System.Collections.Immutable;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Localization.Server.Auth;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;
using Xunit;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Auth")]
public sealed class AuthServiceTests : IDisposable
{
    private readonly Mock<UserManager<UserEntity>> userManagerMock;
    private readonly Mock<SignInManager<UserEntity>> signInManagerMock;
    private readonly Mock<IUserRepository> userRepositoryMock;
    private readonly Mock<IUnitOfWork> unitOfWorkMock;
    private readonly Mock<IOpenIddictApplicationManager> applicationManagerMock;
    private readonly Mock<IOpenIddictAuthorizationManager> authorizationManagerMock;
    private readonly Mock<IOpenIddictTokenManager> tokenManagerMock;
    private readonly Mock<IUserContext> httpUserContextMock;
    private readonly Mock<IValidator<RegisterUserRequest>> registerUserRequestValidatorMock;
    private readonly Mock<IValidator<DeleteUserRequest>> deleteUserRequestValidatorMock;
    private readonly Mock<IAuthOptions> authOptionsMock;
    private readonly Mock<IAuthTransactionService> authTransactionServiceMock;
    private readonly Mock<IEmailService> emailServiceMock;
    private readonly Mock<IValidator<ResendEmailConfirmationRequest>> resendEmailConfirmationRequestValidatorMock;
    private readonly PartitionedRateLimiter<int> emailConfirmationRateLimiter;
    private readonly AuthService authService;

    public AuthServiceTests()
    {
        var userStoreMock = new Mock<IUserStore<UserEntity>>();
        var httpContextAccessorMock = new Mock<IHttpContextAccessor>();
        var claimsFactoryMock = new Mock<IUserClaimsPrincipalFactory<UserEntity>>();

        userManagerMock = new Mock<UserManager<UserEntity>>(userStoreMock.Object, null, null, null, null, null, null, null, null);
        signInManagerMock = new Mock<SignInManager<UserEntity>>(userManagerMock.Object, httpContextAccessorMock.Object, claimsFactoryMock.Object, null, null, null, null);
        userRepositoryMock = new Mock<IUserRepository>();
        unitOfWorkMock = new Mock<IUnitOfWork>();
        applicationManagerMock = new Mock<IOpenIddictApplicationManager>();
        authorizationManagerMock = new Mock<IOpenIddictAuthorizationManager>();
        tokenManagerMock = new Mock<IOpenIddictTokenManager>();
        httpUserContextMock = new Mock<IUserContext>();
        registerUserRequestValidatorMock = new Mock<IValidator<RegisterUserRequest>>();
        deleteUserRequestValidatorMock = new Mock<IValidator<DeleteUserRequest>>();
        authOptionsMock = new Mock<IAuthOptions>();
        authTransactionServiceMock = new Mock<IAuthTransactionService>();
        emailServiceMock = new Mock<IEmailService>();
        resendEmailConfirmationRequestValidatorMock = new Mock<IValidator<ResendEmailConfirmationRequest>>();
        emailConfirmationRateLimiter = PartitionedRateLimiter.Create<int, int>(userId =>
            RateLimitPartition.GetFixedWindowLimiter(userId, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 1,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

        var localizerFactory = new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance);
        authService = new AuthService(
            userManagerMock.Object,
            signInManagerMock.Object,
            userRepositoryMock.Object,
            unitOfWorkMock.Object,
            applicationManagerMock.Object,
            authorizationManagerMock.Object,
            tokenManagerMock.Object,
            httpUserContextMock.Object,
            registerUserRequestValidatorMock.Object,
            deleteUserRequestValidatorMock.Object,
            authOptionsMock.Object,
            authTransactionServiceMock.Object,
            emailServiceMock.Object,
            resendEmailConfirmationRequestValidatorMock.Object,
            emailConfirmationRateLimiter,
            new StringLocalizer<AuthMessages>(localizerFactory));
    }

    public void Dispose()
    {
        emailConfirmationRateLimiter.Dispose();
    }

    [Fact]
    public void PrepareAuthorization_WhenRequestIsValid_ReturnsTransactionId()
    {
        SetupValidWebClientOptions();
        var request = CreateValidWebAuthorizationRequest();

        httpUserContextMock.Setup(x => x.GetTokenRequest()).Returns(request);
        authTransactionServiceMock.Setup(x => x.CreateTransaction(request)).Returns("tx-123");

        var result = authService.PrepareAuthorization();

        Assert.True(result.IsSuccess);
        Assert.Equal("tx-123", result.Value.TransactionId);
        Assert.Null(result.Value.Error);
    }

    [Fact]
    public void PrepareAuthorization_WhenClientIsUnknown_ReturnsUnauthorizedClientError()
    {
        authOptionsMock.SetupGet(x => x.Clients).Returns([]);
        httpUserContextMock.Setup(x => x.GetTokenRequest()).Returns(CreateValidWebAuthorizationRequest());

        var result = authService.PrepareAuthorization();

        authTransactionServiceMock.Verify(x => x.CreateTransaction(It.IsAny<OpenIddictRequest>()), Times.Never);

        Assert.True(result.IsSuccess);
        Assert.Equal(Errors.UnauthorizedClient, result.Value.Error);
    }

    [Fact]
    public void PrepareAuthorization_WhenCredentialsArePassedInQuery_ReturnsInvalidRequestError()
    {
        SetupValidWebClientOptions();
        var request = CreateValidWebAuthorizationRequest();
        request.Password = "secret";

        httpUserContextMock.Setup(x => x.GetTokenRequest()).Returns(request);

        var result = authService.PrepareAuthorization();

        authTransactionServiceMock.Verify(x => x.CreateTransaction(It.IsAny<OpenIddictRequest>()), Times.Never);
        Assert.True(result.IsSuccess);
        Assert.Equal(Errors.InvalidRequest, result.Value.Error);
    }

    [Fact]
    public async Task AuthorizeAsync_WhenRegisterIntentSucceeds_ReturnsRegistrationCreatedAsync()
    {
        SetupValidWebClientOptions();
        httpUserContextMock.Setup(x => x.GetTokenRequest()).Returns(CreateValidWebAuthorizationRequest());
        httpUserContextMock.Setup(x => x.GetAuthorizationSubmission())
            .Returns(new AuthorizationLoginSubmission("register", "user@example.com", "StrongPass123!", "StrongPass123!"));

        registerUserRequestValidatorMock.Setup(x => x.ValidateAsync(It.IsAny<RegisterUserRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        userManagerMock.Setup(x => x.NormalizeEmail("user@example.com")).Returns("USER@EXAMPLE.COM");
        userRepositoryMock.Setup(x => x.UserExistsByEmailAsync("USER@EXAMPLE.COM")).ReturnsAsync(false);
        userRepositoryMock.Setup(x => x.CreateUserAsync(It.IsAny<UserEntity>(), "StrongPass123!")).ReturnsAsync(IdentityResult.Success);
        emailServiceMock.Setup(x => x.SendEmailConfirmationAsync(It.IsAny<UserEntity>())).ReturnsAsync(NoValueResult.Value);

        var result = await authService.AuthorizeAsync();

        userRepositoryMock.Verify(x => x.CreateUserAsync(It.Is<UserEntity>(u => u.Email == "user@example.com" && !u.EmailConfirmed), "StrongPass123!"), Times.Once);
        emailServiceMock.Verify(x => x.SendEmailConfirmationAsync(It.IsAny<UserEntity>()), Times.Once);
        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsRegistrationCreated);
    }

    [Fact]
    public async Task AuthorizeAsync_WhenEmailAlreadyExistsDuringRegistration_ReturnsValidationErrorAsync()
    {
        SetupValidWebClientOptions();
        httpUserContextMock.Setup(x => x.GetTokenRequest()).Returns(CreateValidWebAuthorizationRequest());
        httpUserContextMock.Setup(x => x.GetAuthorizationSubmission())
            .Returns(new AuthorizationLoginSubmission("register", "user@example.com", "StrongPass123!", "StrongPass123!"));

        registerUserRequestValidatorMock.Setup(x => x.ValidateAsync(It.IsAny<RegisterUserRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        userManagerMock.Setup(x => x.NormalizeEmail("user@example.com")).Returns("USER@EXAMPLE.COM");
        userRepositoryMock.Setup(x => x.UserExistsByEmailAsync("USER@EXAMPLE.COM")).ReturnsAsync(true);

        var result = await authService.AuthorizeAsync();

        userRepositoryMock.Verify(x => x.CreateUserAsync(It.IsAny<UserEntity>(), It.IsAny<string>()), Times.Never);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(EmailConfirmationStatus.EmailAlreadyRegisteredErrorCode, result.Error.Code);
    }

    [Fact]
    public async Task AuthorizeAsync_WhenIntentIsInvalid_ReturnsValidationErrorAsync()
    {
        httpUserContextMock.Setup(x => x.GetAuthorizationSubmission())
            .Returns(new AuthorizationLoginSubmission("invalid-intent", "user@example.com", "pass", null));

        var result = await authService.AuthorizeAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task ConfirmEmailAsync_WhenUserAndCodeAreValid_ConfirmsEmailAsync()
    {
        var user = new UserEntity { Id = 5, Email = "user@example.com" };
        var encodedCode = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("raw-confirmation-token"));

        userRepositoryMock.Setup(x => x.GetAsync(5)).ReturnsAsync(user);
        userManagerMock.Setup(x => x.ConfirmEmailAsync(user, "raw-confirmation-token")).ReturnsAsync(IdentityResult.Success);

        var result = await authService.ConfirmEmailAsync("5", encodedCode);

        userManagerMock.Verify(x => x.ConfirmEmailAsync(user, "raw-confirmation-token"), Times.Once);
        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("invalid-id", "dGVzdA")]
    [InlineData("0", "dGVzdA")]
    [InlineData("5", "%%%not-base64%%%")]
    public async Task ConfirmEmailAsync_WhenParametersAreInvalid_ReturnsValidationErrorAsync(string userId, string confirmationCode)
    {
        var result = await authService.ConfirmEmailAsync(userId, confirmationCode);

        userRepositoryMock.Verify(x => x.GetAsync(It.IsAny<int>()), Times.Never);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task ResendEmailConfirmationAsync_WhenUserIsUnconfirmed_RespectsRateLimitAsync()
    {
        var request = new ResendEmailConfirmationRequest { Email = "user@example.com" };
        var user = new UserEntity { Id = 10, Email = "user@example.com", EmailConfirmed = false };

        resendEmailConfirmationRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        userManagerMock.Setup(x => x.NormalizeEmail("user@example.com")).Returns("USER@EXAMPLE.COM");
        userRepositoryMock.Setup(x => x.GetUserByEmailAsync("USER@EXAMPLE.COM")).ReturnsAsync(user);
        emailServiceMock.Setup(x => x.SendEmailConfirmationAsync(user)).ReturnsAsync(NoValueResult.Value);

        var firstResult = await authService.ResendEmailConfirmationAsync(request);
        var secondResult = await authService.ResendEmailConfirmationAsync(request);

        emailServiceMock.Verify(x => x.SendEmailConfirmationAsync(user), Times.Once);
        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsSuccess);
    }

    [Fact]
    public async Task LoginAsync_WhenCredentialsAreValidAndEmailConfirmed_ReturnsPrincipalAsync()
    {
        var user = new UserEntity
        {
            Id = 1,
            Email = "user@example.com",
            UserName = "user@example.com",
            EmailConfirmed = true
        };
        var client = new object();
        var authorization = new object();

        userManagerMock.Setup(x => x.NormalizeEmail("user@example.com")).Returns("USER@EXAMPLE.COM");
        userRepositoryMock.Setup(x => x.GetUserByEmailAsync("USER@EXAMPLE.COM")).ReturnsAsync(user);
        signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, "ValidPassword123!", true)).ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
        applicationManagerMock.Setup(x => x.FindByClientIdAsync(AuthConstants.WebClientId, It.IsAny<CancellationToken>())).ReturnsAsync(client);
        applicationManagerMock.Setup(x => x.GetIdAsync(client, It.IsAny<CancellationToken>())).ReturnsAsync("app-id-1");
        userManagerMock.Setup(x => x.GetSecurityStampAsync(user)).ReturnsAsync("stamp-1");
        userManagerMock.Setup(x => x.GetRolesAsync(user)).ReturnsAsync(["Admin"]);
        authorizationManagerMock.Setup(x => x.GetIdAsync(authorization, It.IsAny<CancellationToken>())).ReturnsAsync("auth-id-1");
        authorizationManagerMock
            .Setup(x => x.CreateAsync(
                It.IsAny<ClaimsIdentity>(),
                "1",
                "app-id-1",
                AuthorizationTypes.Permanent,
                It.IsAny<ImmutableArray<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(authorization);

        var result = await authService.LoginAsync("user@example.com", "ValidPassword123!", AuthConstants.WebClientId, [AuthConstants.ApiScope, Scopes.OfflineAccess]);

        Assert.True(result.IsSuccess);
        Assert.Equal("1", result.Value.GetClaim(Claims.Subject));
        Assert.Equal("auth-id-1", result.Value.GetAuthorizationId());
    }

    [Fact]
    public async Task LoginAsync_WhenEmailIsNotConfirmed_ReturnsForbiddenErrorAsync()
    {
        var user = new UserEntity
        {
            Id = 1,
            Email = "user@example.com",
            EmailConfirmed = false
        };

        userManagerMock.Setup(x => x.NormalizeEmail("user@example.com")).Returns("USER@EXAMPLE.COM");
        userRepositoryMock.Setup(x => x.GetUserByEmailAsync("USER@EXAMPLE.COM")).ReturnsAsync(user);
        signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, "ValidPassword123!", true)).ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);

        var result = await authService.LoginAsync("user@example.com", "ValidPassword123!", AuthConstants.WebClientId, [AuthConstants.ApiScope]);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal(EmailConfirmationStatus.RequiredErrorCode, result.Error.Code);
    }

    [Fact]
    public async Task RefreshAsync_WhenSecurityStampChanged_ReturnsUnauthorizedErrorAsync()
    {
        var user = new UserEntity { Id = 1, Email = "user@example.com" };
        var identity = new ClaimsIdentity("OpenIddict");
        identity.SetClaim(Claims.Subject, "1");
        identity.SetClaim(AuthConstants.SecurityStampClaim, "old-stamp");
        var principal = new ClaimsPrincipal(identity);

        userRepositoryMock.Setup(x => x.GetAsync(1)).ReturnsAsync(user);
        userManagerMock.Setup(x => x.IsLockedOutAsync(user)).ReturnsAsync(false);
        userManagerMock.Setup(x => x.GetSecurityStampAsync(user)).ReturnsAsync("new-stamp");

        var result = await authService.RefreshAsync(principal, [AuthConstants.ApiScope]);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    [Fact]
    public async Task LogoutAsync_WhenSessionIsValid_RevokesSessionAndCommitsAsync()
    {
        var authorization = new object();

        httpUserContextMock.Setup(x => x.GetSessionId()).Returns("auth-1");
        httpUserContextMock.Setup(x => x.GetUserId()).Returns(1);
        authorizationManagerMock.Setup(x => x.FindByIdAsync("auth-1", It.IsAny<CancellationToken>())).ReturnsAsync(authorization);
        authorizationManagerMock.Setup(x => x.GetSubjectAsync(authorization, It.IsAny<CancellationToken>())).ReturnsAsync("1");
        authorizationManagerMock.Setup(x => x.TryRevokeAsync(authorization, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await authService.LogoutAsync();

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Once);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteUserAsync_WhenPasswordIsValid_DeletesUserAndCommitsAsync()
    {
        var request = new DeleteUserRequest { Password = "ValidPassword123!" };
        var user = new UserEntity { Id = 1, Email = "user@example.com" };

        deleteUserRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        httpUserContextMock.Setup(x => x.GetUserId()).Returns(1);
        userRepositoryMock.Setup(x => x.GetAsync(1)).ReturnsAsync(user);
        signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, request.Password, true)).ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
        userManagerMock.Setup(x => x.UpdateSecurityStampAsync(user)).ReturnsAsync(IdentityResult.Success);

        var result = await authService.DeleteUserAsync(request);

        userRepositoryMock.Verify(x => x.Delete(user), Times.Once);
        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Once);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteUserAsync_WhenUpdateSecurityStampFails_RollsBackTransactionAsync()
    {
        var request = new DeleteUserRequest { Password = "ValidPassword123!" };
        var user = new UserEntity { Id = 1, Email = "user@example.com" };

        deleteUserRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        httpUserContextMock.Setup(x => x.GetUserId()).Returns(1);
        userRepositoryMock.Setup(x => x.GetAsync(1)).ReturnsAsync(user);
        signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, request.Password, true)).ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
        userManagerMock.Setup(x => x.UpdateSecurityStampAsync(user))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "ConcurrencyFailure", Description = "Changed" }));

        var result = await authService.DeleteUserAsync(request);

        unitOfWorkMock.Verify(x => x.RollbackTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Never);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    private void SetupValidWebClientOptions()
    {
        authOptionsMock.SetupGet(x => x.Clients).Returns(
        [
            new AuthClientOptions
            {
                ClientId = AuthConstants.WebClientId,
                Enabled = true,
                Scopes = [AuthConstants.ApiScope, Scopes.OfflineAccess, Scopes.Roles]
            }
        ]);
    }

    private static OpenIddictRequest CreateValidWebAuthorizationRequest()
    {
        return new OpenIddictRequest
        {
            ClientId = AuthConstants.WebClientId,
            RedirectUri = "https://localhost:7102/authentication/login-callback",
            Scope = $"{AuthConstants.ApiScope} {Scopes.OfflineAccess}"
        };
    }
}
