using Moq;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.OpenIddictAuth;
using Xunit;

namespace PublicSafetyHub.Tests.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Auth")]
public class TokenServiceTests
{
    private readonly Mock<IAuthService> authServiceMock;
    private readonly Mock<IAuthOptions> authOptionsMock;
    private readonly Mock<IUserContext> httpUserContextMock;
    private readonly Mock<IWebSessionService> webSessionServiceMock;
    private readonly TokenService tokenService;

    public TokenServiceTests()
    {
        authServiceMock = new Mock<IAuthService>();
        authOptionsMock = new Mock<IAuthOptions>();
        httpUserContextMock = new Mock<IUserContext>();
        webSessionServiceMock = new Mock<IWebSessionService>();
        tokenService = new TokenService(
            authServiceMock.Object,
            authOptionsMock.Object,
            httpUserContextMock.Object,
            webSessionServiceMock.Object);
    }
}
