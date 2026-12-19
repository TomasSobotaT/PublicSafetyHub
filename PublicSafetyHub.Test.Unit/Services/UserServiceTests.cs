using PublicSafetyHub.Localization.Server.Api;
using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Moq;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Models.Users;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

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
            userContextMock.Object,
            TestLocalizer.Create<ApiMessages>());
    }

    [Fact]
    public async Task GetUsersAsync_WhenValidRequest_ReturnUsersAsync()
    {
        var request = new FilteredRequest<UserFilter>
        {
            Filter = new UserFilter(),
            PageNumber = 1,
            PageSize = 10
        };

        paginationValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        var result = await userService.GetUsersAsync(request);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task GetUsersAsync_WhenInvalidRequest_ReturnFailureAsync()
    {
        var request = new FilteredRequest<UserFilter>
        {
            Filter = new UserFilter(),
            PageNumber = 1,
            PageSize = -1
        };

        paginationValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult([new FluentValidation.Results.ValidationFailure(nameof(PaginationRequest.PageSize), "Invalid page size.")]));

        var result = await userService.GetUsersAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("Invalid page size.", result.Error.Message);
    }

    [Fact]
    public async Task BlockUserAsync_WhenRequestIsValid_ReturnSuccessAsync()
    {
        var userId = 1;
        var request = new BlockUserRequest { IsBlocked = false };

        var userEntity = new UserEntity
        {
            Id = userId,
            IsBlocked = false
        };

        userContextMock.Setup(x => x.GetUserId()).Returns(userId);
        userRepositoryMock.Setup(x => x.GetAsync(userId)).ReturnsAsync(new UserEntity { Id = userId, IsBlocked = false });
        userManagerMock.Setup(x => x.UpdateSecurityStampAsync(userEntity)).ReturnsAsync(IdentityResult.Success);

        var result = await userService.BlockUserAsync(userId, request);

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Once);
        userRepositoryMock.Verify(x => x.Update(It.IsAny<UserEntity>()), Times.Once);
        userRepositoryMock.Verify(x => x.Delete(It.IsAny<UserEntity>()), Times.Never);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task BlockUserAsync_WhenUserIsNull_ReturnsNotFoundAsync()
    {
        var adminUserId = 99;
        var targetUserId = 1;
        var request = new BlockUserRequest { IsBlocked = true };

        userContextMock.Setup(x => x.GetUserId()).Returns(adminUserId);
        userRepositoryMock.Setup(x => x.GetAsync(targetUserId)).ReturnsAsync((UserEntity)null);

        var result = await userService.BlockUserAsync(targetUserId, request);

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Never);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Never);
        userRepositoryMock.Verify(x => x.Update(It.IsAny<UserEntity>()), Times.Never);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task DeleteUserAsync_WhenRequestIsValid_ReturnSuccessAsync()
    {
        var adminUserId = 99;
        var targetUserId = 1;

        var request = new BlockUserRequest { IsBlocked = true };

        var userEntity = new UserEntity
        {
            Id = targetUserId,
            IsBlocked = false
        };

        userContextMock.Setup(x => x.GetUserId()).Returns(adminUserId);
        userRepositoryMock.Setup(x => x.GetAsync(targetUserId)).ReturnsAsync(userEntity);
        userManagerMock.Setup(x => x.UpdateSecurityStampAsync(userEntity)).ReturnsAsync(IdentityResult.Success);

        var result = await userService.DeleteUserAsync(targetUserId);

        unitOfWorkMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        unitOfWorkMock.Verify(x => x.CommitTransactionAsync(), Times.Once);
        userRepositoryMock.Verify(x => x.Update(It.IsAny<UserEntity>()), Times.Never);
        userRepositoryMock.Verify(x => x.Delete(It.IsAny<UserEntity>()), Times.Once);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteUserAsync_WhenRequestIsInvalid_ReturnFailureAsync()
    {
        var adminUserId = 1;
        var targetUserId = 1;

        userContextMock.Setup(x => x.GetUserId()).Returns(adminUserId);

        var result = await userService.DeleteUserAsync(targetUserId);

        Assert.False(result.IsSuccess);
    }
}
