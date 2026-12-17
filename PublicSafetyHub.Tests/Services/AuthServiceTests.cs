using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Moq;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Models.Auth.Requests;
using Xunit;

namespace PublicSafetyHub.Tests.Services;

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
            emailConfirmationRateLimiter);
    }

    public void Dispose()
    {
        emailConfirmationRateLimiter.Dispose();
    }
}
