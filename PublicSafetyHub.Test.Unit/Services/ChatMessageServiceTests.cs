using PublicSafetyHub.Localization.Server.Api;
using AutoMapper;
using FluentValidation;
using Moq;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.Specifications;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Models.Chat;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Chat")]
public class ChatMessageServiceTests
{
    private readonly Mock<IChatConversationRepository> chatConversationRepositoryMock;
    private readonly Mock<IChatMessageRepository> chatMessageRepositoryMock;
    private readonly Mock<IUserContext> userContextMock;
    private readonly Mock<IMapper> mapperMock;
    private readonly Mock<IValidator<PaginationRequest>> paginationRequestValidatorMock;
    private readonly Mock<IValidator<ChatMessageFilter>> chatMessageFilterValidatorMock;
    private readonly ChatMessageService chatMessageService;

    public ChatMessageServiceTests()
    {
        chatConversationRepositoryMock = new Mock<IChatConversationRepository>();
        chatMessageRepositoryMock = new Mock<IChatMessageRepository>();
        userContextMock = new Mock<IUserContext>();
        mapperMock = new Mock<IMapper>();
        paginationRequestValidatorMock = new Mock<IValidator<PaginationRequest>>();
        chatMessageFilterValidatorMock = new Mock<IValidator<ChatMessageFilter>>();

        chatMessageService = new ChatMessageService(
            chatConversationRepositoryMock.Object,
            chatMessageRepositoryMock.Object,
            userContextMock.Object,
            mapperMock.Object,
            paginationRequestValidatorMock.Object,
            chatMessageFilterValidatorMock.Object,
            TestLocalizer.Create<ApiMessages>());
    }

    [Fact]
    public async Task GetChatMessagesAsync_WhenRequestIsValid_ReturnsMessagesAsync()
    {
        var conversationId = Guid.NewGuid();
        var userId = 1;
        var request = new FilteredRequest<ChatMessageFilter>
        {
            PageNumber = 1,
            PageSize = 20
        };

        userContextMock.Setup(x => x.IsAuthenticated()).Returns(true);
        userContextMock.Setup(x => x.GetUserId()).Returns(userId);

        paginationRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        chatConversationRepositoryMock.Setup(x => x.GetAsync(conversationId))
            .ReturnsAsync(new ChatConversationEntity
            {
                Id = conversationId,
                UserId = userId
            });

        var entityPage = new PagedResult<ChatMessageEntity>
        {
            Items = [new ChatMessageEntity { Id = Guid.NewGuid(), ConversationId = conversationId, Content = "Hello" }],
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 20
        };

        var mappedPage = new PagedResult<ChatMessage>
        {
            Items = [new ChatMessage { Id = entityPage.Items[0].Id, Content = "Hello" }],
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 20
        };

        chatMessageRepositoryMock.Setup(x => x.GetPagedAsync(It.IsAny<ISpecification<ChatMessageEntity>>(), request, true, false))
            .ReturnsAsync(entityPage);

        mapperMock.Setup(x => x.Map<PagedResult<ChatMessage>>(entityPage))
            .Returns(mappedPage);

        var result = await chatMessageService.GetChatMessagesAsync(conversationId, request);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Items);
    }

    [Fact]
    public async Task GetChatMessagesAsync_WhenUserHasNoVerifiedIdentity_ReturnsUnauthorizedAsync()
    {
        var conversationId = Guid.NewGuid();
        var request = new FilteredRequest<ChatMessageFilter>();

        userContextMock.Setup(x => x.IsAuthenticated()).Returns(false);
        userContextMock.Setup(x => x.GetAnonymousUserId()).Returns((Guid?)null);

        var result = await chatMessageService.GetChatMessagesAsync(conversationId, request);

        chatConversationRepositoryMock.Verify(x => x.GetAsync(It.IsAny<Guid>()), Times.Never);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    [Fact]
    public async Task GetChatMessagesAsync_WhenConversationBelongsToAnotherUser_ReturnsNotFoundAsync()
    {
        var conversationId = Guid.NewGuid();
        var request = new FilteredRequest<ChatMessageFilter>();

        userContextMock.Setup(x => x.IsAuthenticated()).Returns(true);
        userContextMock.Setup(x => x.GetUserId()).Returns(1);

        paginationRequestValidatorMock.Setup(x => x.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        chatConversationRepositoryMock.Setup(x => x.GetAsync(conversationId))
            .ReturnsAsync(new ChatConversationEntity
            {
                Id = conversationId,
                UserId = 99
            });

        var result = await chatMessageService.GetChatMessagesAsync(conversationId, request);

        chatMessageRepositoryMock.Verify(x => x.GetPagedAsync(It.IsAny<ISpecification<ChatMessageEntity>>(), It.IsAny<PaginationRequest>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }
}
