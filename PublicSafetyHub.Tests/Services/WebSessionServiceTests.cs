using Moq;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Repositories;
using Xunit;

namespace PublicSafetyHub.Tests.Services;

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
            unitOfWorkMock.Object);
    }
}
