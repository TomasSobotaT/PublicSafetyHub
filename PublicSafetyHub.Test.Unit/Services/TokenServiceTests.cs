using Moq;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.OpenIddictAuth;
using System.Security.Claims;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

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

    [Fact]
    public async Task Exchange_WhenCalled_ReturnSuccessResultAsync()
    {
        httpUserContextMock.Setup(x => x.GetTokenRequest()).Returns(new OpenIddictRequest
        {
            ClientId = AuthConstants.WebClientId,
            GrantType = "authorization_code"
        });

        var principal = new ClaimsPrincipal(new ClaimsIdentity("OpenIddict"));
        principal.SetScopes(AuthConstants.ApiScope, "offline_access");

        httpUserContextMock.Setup(x => x.GetTokenPrincipalAsync()).ReturnsAsync(principal);

        authOptionsMock.SetupGet(x => x.Clients).Returns(
        [
            new AuthClientOptions
            {
                ClientId = AuthConstants.WebClientId,
                Enabled = true,
                Scopes = [AuthConstants.ApiScope, "offline_access"]
            }
        ]);

        authServiceMock.Setup(x => x.RefreshAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(principal);

        var result = await tokenService.ExchangeAsync();

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Exchange_WhenClientIdInvalid_ReturnFailureResultAsync()
    {
        httpUserContextMock.Setup(x => x.GetTokenRequest()).Returns(new OpenIddictRequest
        {
            ClientId = "bad_client_id",
            GrantType = "authorization_code"
        });

        var result = await tokenService.ExchangeAsync();

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Exchange_WhenPrincipalNull_ReturnFailureResultAsync()
    {
        httpUserContextMock.Setup(x => x.GetTokenRequest()).Returns(new OpenIddictRequest
        {
            ClientId = AuthConstants.WebClientId,
            GrantType = "authorization_code"
        });

        ClaimsPrincipal principal = null;

        httpUserContextMock.Setup(x => x.GetTokenPrincipalAsync()).ReturnsAsync(principal);

        authOptionsMock.SetupGet(x => x.Clients).Returns(
        [
            new AuthClientOptions
            {
                ClientId = AuthConstants.WebClientId,
                Enabled = true,
                Scopes = [AuthConstants.ApiScope, "offline_access"]
            }
        ]);

        authServiceMock.Setup(x => x.RefreshAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(principal);

        var result = await tokenService.ExchangeAsync();

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task RefreshWebSession_WhenCalled_ReturnSuccessResultAsync()
    {
        httpUserContextMock.Setup(x => x.GetTokenRequest()).Returns(new OpenIddictRequest
        {
            ClientId = AuthConstants.WebClientId,
            GrantType = "refresh_token"
        });

        webSessionServiceMock.SetupGet(x => x.HasPendingRefresh).Returns(true);

        var principal = new ClaimsPrincipal(new ClaimsIdentity("OpenIddict"));
        principal.SetScopes(AuthConstants.ApiScope, "offline_access");

        httpUserContextMock.Setup(x => x.GetTokenPrincipalAsync()).ReturnsAsync(principal);

        authOptionsMock.SetupGet(x => x.Clients).Returns(
        [
            new AuthClientOptions
            {
                ClientId = AuthConstants.WebClientId,
                Enabled = true,
                Scopes = [AuthConstants.ApiScope, "offline_access"]
            }
        ]);

        authServiceMock.Setup(x => x.RefreshAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(principal);

        var result = await tokenService.RefreshWebSessionAsync();

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task RefreshWebSession_WhenIsNotWebSessionRefresh_ReturnsFailureResultAsync()
    {
        httpUserContextMock.Setup(x => x.GetTokenRequest()).Returns(new OpenIddictRequest
        {
            ClientId = "invalid_client_id",
            GrantType = "invalid_grant_type"
        });

        var result = await tokenService.RefreshWebSessionAsync();

        Assert.False(result.IsSuccess);
    }
}
