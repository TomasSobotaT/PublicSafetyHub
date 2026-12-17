using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Moq;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using Xunit;

namespace PublicSafetyHub.Tests.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Users")]
public class UserServiceTests
{
    private readonly Mock<IUserRepository> userRepositoryMock;
    private readonly Mock<IMapper> mapperMock;
    private readonly Mock<IValidator<PaginationRequest>> paginationValidatorMock;
    private readonly Mock<UserManager<UserEntity>> userManagerMock;
    private readonly Mock<IOpenIddictAuthorizationManager> authorizationManagerMock;
    private readonly Mock<IOpenIddictTokenManager> tokenManagerMock;
    private readonly Mock<IUnitOfWork> unitOfWorkMock;
    private readonly Mock<IUserContext> userContextMock;
    private readonly UserService userService;

    public UserServiceTests()
    {
        var userStoreMock = new Mock<IUserStore<UserEntity>>();

        userRepositoryMock = new Mock<IUserRepository>();
        mapperMock = new Mock<IMapper>();
        paginationValidatorMock = new Mock<IValidator<PaginationRequest>>();
        userManagerMock = new Mock<UserManager<UserEntity>>(userStoreMock.Object, null, null, null, null, null, null, null, null);
        authorizationManagerMock = new Mock<IOpenIddictAuthorizationManager>();
        tokenManagerMock = new Mock<IOpenIddictTokenManager>();
        unitOfWorkMock = new Mock<IUnitOfWork>();
        userContextMock = new Mock<IUserContext>();

        userService = new UserService(
            userRepositoryMock.Object,
            mapperMock.Object,
            paginationValidatorMock.Object,
            userManagerMock.Object,
            authorizationManagerMock.Object,
            tokenManagerMock.Object,
            unitOfWorkMock.Object,
            userContextMock.Object);
    }
}
