using PublicSafetyHub.Localization.Server.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Integration.Repositories.Interfaces;
using PublicSafetyHub.Models.Auth.Responses;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Users")]
public class EmailServiceTests
{
    private readonly Mock<UserManager<UserEntity>> userManagerMock;
    private readonly Mock<IAuthOptions> authOptionsMock;
    private readonly Mock<IEmailRepository> emailRepositoryMock;
    private readonly Mock<ILogger<EmailService>> loggerMock;
    private readonly EmailService emailService;

    public EmailServiceTests()
    {
        var userStoreMock = new Mock<IUserStore<UserEntity>>();
        userManagerMock = new Mock<UserManager<UserEntity>>(userStoreMock.Object, null, null, null, null, null, null, null, null);
        authOptionsMock = new Mock<IAuthOptions>();
        emailRepositoryMock = new Mock<IEmailRepository>();
        loggerMock = new Mock<ILogger<EmailService>>();

        emailService = new EmailService(
            userManagerMock.Object,
            authOptionsMock.Object,
            emailRepositoryMock.Object,
            loggerMock.Object,
            TestLocalizer.Create<AuthMessages>());
    }

    [Fact]
    public async Task SendEmailConfirmationAsync_WhenEmailIsAccepted_ReturnsSuccessAsync()
    {
        var user = new UserEntity
        {
            Id = 1,
            Email = "user@example.com"
        };

        userManagerMock.Setup(x => x.GenerateEmailConfirmationTokenAsync(user))
            .ReturnsAsync("test-confirmation-token");

        authOptionsMock.SetupGet(x => x.Issuer)
            .Returns("https://localhost:7102");

        emailRepositoryMock.Setup(x => x.SendEmailAsync(user.Email, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(EmailSendStatus.Accepted);

        var result = await emailService.SendEmailConfirmationAsync(user);

        emailRepositoryMock.Verify(
            x => x.SendEmailAsync(
                user.Email,
                It.IsAny<string>(),
                It.Is<string>(body => body.Contains("/api/v1/auth/confirm-email") && body.Contains("userId=1")),
                It.IsAny<string>()),
            Times.Once);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(EmailSendStatus.NotSent)]
    [InlineData(EmailSendStatus.Unknown)]
    public async Task SendEmailConfirmationAsync_WhenEmailIsNotAccepted_ReturnsUnavailableAsync(EmailSendStatus sendStatus)
    {
        var user = new UserEntity
        {
            Id = 1,
            Email = "user@example.com"
        };

        userManagerMock.Setup(x => x.GenerateEmailConfirmationTokenAsync(user))
            .ReturnsAsync("test-confirmation-token");

        authOptionsMock.SetupGet(x => x.Issuer)
            .Returns("https://localhost:7102");

        emailRepositoryMock.Setup(x => x.SendEmailAsync(user.Email, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(sendStatus);

        var result = await emailService.SendEmailConfirmationAsync(user);

        emailRepositoryMock.Verify(x => x.SendEmailAsync(user.Email, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unavailable, result.Error.Type);
        Assert.Equal(EmailConfirmationStatus.SendFailedErrorCode, result.Error.Code);
    }
}
