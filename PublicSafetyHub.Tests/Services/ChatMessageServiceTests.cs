using AutoMapper;
using FluentValidation;
using Moq;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Models.Chat;
using Xunit;

namespace PublicSafetyHub.Tests.Services;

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
            chatMessageFilterValidatorMock.Object);
    }
}
