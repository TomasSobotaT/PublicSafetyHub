using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Moq;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Localization.Server.Auth;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Auth")]
public sealed class AuthRegistrationServiceTests : IDisposable
{
    private readonly Mock<UserManager<UserEntity>> userManagerMock;
    private readonly Mock<IUserRepository> userRepositoryMock;
    private readonly Mock<IEmailService> emailServiceMock;
    private readonly Mock<IValidator<RegisterUserRequest>> registerUserRequestValidatorMock;
    private readonly Mock<IValidator<ResendEmailConfirmationRequest>> resendEmailConfirmationRequestValidatorMock;
    private readonly PartitionedRateLimiter<int> emailConfirmationRateLimiter;
    private readonly AuthRegistrationService authRegistrationService;

    public AuthRegistrationServiceTests()
    {
        var userStoreMock = new Mock<IUserStore<UserEntity>>();

        userManagerMock = new Mock<UserManager<UserEntity>>(userStoreMock.Object, null, null, null, null, null, null, null, null);
        userRepositoryMock = new Mock<IUserRepository>();
        emailServiceMock = new Mock<IEmailService>();
        registerUserRequestValidatorMock = new Mock<IValidator<RegisterUserRequest>>();
        resendEmailConfirmationRequestValidatorMock = new Mock<IValidator<ResendEmailConfirmationRequest>>();
        emailConfirmationRateLimiter = PartitionedRateLimiter.Create<int, int>(userId =>
            RateLimitPartition.GetFixedWindowLimiter(userId, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 1,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

        authRegistrationService = new AuthRegistrationService(
            userManagerMock.Object,
            userRepositoryMock.Object,
            emailServiceMock.Object,
            registerUserRequestValidatorMock.Object,
            resendEmailConfirmationRequestValidatorMock.Object,
            emailConfirmationRateLimiter,
            TestLocalizer.Create<AuthMessages>());
    }

    public void Dispose()
    {
        emailConfirmationRateLimiter.Dispose();
    }

    [Fact]
    public async Task RegisterUserAsync_WhenRequestIsValid_CreatesUserAndSendsConfirmationEmailAsync()
    {
        var request = new RegisterUserRequest { Email = "user@example.com", Password = "StrongPass123!", ConfirmPassword = "StrongPass123!" };

        registerUserRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        userManagerMock.Setup(x => x.NormalizeEmail("user@example.com")).Returns("USER@EXAMPLE.COM");
        userRepositoryMock.Setup(x => x.UserExistsByEmailAsync("USER@EXAMPLE.COM")).ReturnsAsync(false);
        userManagerMock.Setup(x => x.CreateAsync(It.IsAny<UserEntity>(), "StrongPass123!")).ReturnsAsync(IdentityResult.Success);
        emailServiceMock.Setup(x => x.SendEmailConfirmationAsync(It.IsAny<UserEntity>())).ReturnsAsync(NoValueResult.Value);

        var result = await authRegistrationService.RegisterUserAsync(request);

        userManagerMock.Verify(x => x.CreateAsync(It.Is<UserEntity>(u => u.Email == "user@example.com" && !u.EmailConfirmed), "StrongPass123!"), Times.Once);
        emailServiceMock.Verify(x => x.SendEmailConfirmationAsync(It.IsAny<UserEntity>()), Times.Once);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task RegisterUserAsync_WhenEmailAlreadyExists_ReturnsValidationErrorAsync()
    {
        var request = new RegisterUserRequest { Email = "user@example.com", Password = "StrongPass123!", ConfirmPassword = "StrongPass123!" };

        registerUserRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        userManagerMock.Setup(x => x.NormalizeEmail("user@example.com")).Returns("USER@EXAMPLE.COM");
        userRepositoryMock.Setup(x => x.UserExistsByEmailAsync("USER@EXAMPLE.COM")).ReturnsAsync(true);

        var result = await authRegistrationService.RegisterUserAsync(request);

        userManagerMock.Verify(x => x.CreateAsync(It.IsAny<UserEntity>(), It.IsAny<string>()), Times.Never);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(EmailConfirmationStatus.EmailAlreadyRegisteredErrorCode, result.Error.Code);
    }

    [Fact]
    public async Task ConfirmEmailAsync_WhenUserAndCodeAreValid_ConfirmsEmailAsync()
    {
        var user = new UserEntity { Id = 5, Email = "user@example.com" };
        var encodedCode = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("raw-confirmation-token"));

        userRepositoryMock.Setup(x => x.GetAsync(5)).ReturnsAsync(user);
        userManagerMock.Setup(x => x.ConfirmEmailAsync(user, "raw-confirmation-token")).ReturnsAsync(IdentityResult.Success);

        var result = await authRegistrationService.ConfirmEmailAsync("5", encodedCode);

        userManagerMock.Verify(x => x.ConfirmEmailAsync(user, "raw-confirmation-token"), Times.Once);
        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("invalid-id", "dGVzdA")]
    [InlineData("0", "dGVzdA")]
    [InlineData("5", "%%%not-base64%%%")]
    public async Task ConfirmEmailAsync_WhenParametersAreInvalid_ReturnsValidationErrorAsync(string userId, string confirmationCode)
    {
        var result = await authRegistrationService.ConfirmEmailAsync(userId, confirmationCode);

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
        userRepositoryMock.Setup(x => x.GetUserByEmailAsync("USER@EXAMPLE.COM", false)).ReturnsAsync(user);
        emailServiceMock.Setup(x => x.SendEmailConfirmationAsync(user)).ReturnsAsync(NoValueResult.Value);

        var firstResult = await authRegistrationService.ResendEmailConfirmationAsync(request);
        var secondResult = await authRegistrationService.ResendEmailConfirmationAsync(request);

        emailServiceMock.Verify(x => x.SendEmailConfirmationAsync(user), Times.Once);
        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsSuccess);
    }
}
