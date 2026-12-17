using System.Threading.RateLimiting;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Moq;
using PublicSafetyHub.AI.Agents.Interfaces;
using PublicSafetyHub.AI.Tools.Interfaces;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Models.Chat;
using Xunit;
using AiChatMessage = Microsoft.Extensions.AI.ChatMessage;
using AiChatOptions = Microsoft.Extensions.AI.ChatOptions;
using AiChatResponse = Microsoft.Extensions.AI.ChatResponse;

namespace PublicSafetyHub.Tests.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "Chat")]
public sealed class ChatServiceTests : IDisposable
{
    private readonly Mock<IAgent> searchAgentMock;
    private readonly Mock<IAgent> internalAgentMock;
    private readonly Mock<IChatOptions> chatOptionsMock;
    private readonly Mock<IArticleSearchTool> articleSearchToolMock;
    private readonly Mock<IArticleStatisticsTool> articleStatisticsToolMock;
    private readonly Mock<IDocumentSearchTool> documentSearchToolMock;
    private readonly Mock<IEmailTool> emailToolMock;
    private readonly Mock<IUserContext> userContextMock;
    private readonly Mock<IChatConversationRepository> chatConversationRepositoryMock;
    private readonly Mock<IChatMessageRepository> chatMessageRepositoryMock;
    private readonly Mock<IChatAgentSessionRepository> chatAgentSessionRepositoryMock;
    private readonly Mock<IUnitOfWork> unitOfWorkMock;
    private readonly PartitionedRateLimiter<Guid> conversationRunLimiter;
    private readonly ChatService chatService;

    public ChatServiceTests()
    {
        searchAgentMock = new Mock<IAgent>();
        internalAgentMock = new Mock<IAgent>();
        chatOptionsMock = new Mock<IChatOptions>();
        articleSearchToolMock = new Mock<IArticleSearchTool>();
        articleStatisticsToolMock = new Mock<IArticleStatisticsTool>();
        documentSearchToolMock = new Mock<IDocumentSearchTool>();
        emailToolMock = new Mock<IEmailTool>();
        userContextMock = new Mock<IUserContext>();
        chatConversationRepositoryMock = new Mock<IChatConversationRepository>();
        chatMessageRepositoryMock = new Mock<IChatMessageRepository>();
        chatAgentSessionRepositoryMock = new Mock<IChatAgentSessionRepository>();
        unitOfWorkMock = new Mock<IUnitOfWork>();
        conversationRunLimiter = PartitionedRateLimiter.Create<Guid, Guid>(id =>
            RateLimitPartition.GetConcurrencyLimiter(id, _ => new ConcurrencyLimiterOptions
            {
                PermitLimit = 1,
                QueueLimit = 0
            }));

        chatService = new ChatService(
            searchAgentMock.Object,
            internalAgentMock.Object,
            chatOptionsMock.Object,
            articleSearchToolMock.Object,
            articleStatisticsToolMock.Object,
            documentSearchToolMock.Object,
            emailToolMock.Object,
            userContextMock.Object,
            chatConversationRepositoryMock.Object,
            chatMessageRepositoryMock.Object,
            chatAgentSessionRepositoryMock.Object,
            unitOfWorkMock.Object,
            conversationRunLimiter);
    }

    public void Dispose()
    {
        conversationRunLimiter.Dispose();
    }

    [Fact]
    public async Task AskAsync_WhenRequestIsValid_SavesMessagesAndReturnsAnswerAsync()
    {
        var chatClientMock = new Mock<IChatClient>();
        chatClientMock
            .Setup(x => x.GetResponseAsync(It.IsAny<IEnumerable<AiChatMessage>>(), It.IsAny<AiChatOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiChatResponse(new AiChatMessage(ChatRole.Assistant, "Test AI answer")));

        searchAgentMock
            .Setup(x => x.CreateAgent(It.IsAny<IEnumerable<IAgentTool>>(), It.IsAny<bool>()))
            .Returns(new ChatClientAgent(chatClientMock.Object));

        chatOptionsMock.SetupGet(x => x.MaxQueryLength).Returns(16000);
        userContextMock.Setup(x => x.IsAuthenticated()).Returns(true);
        userContextMock.Setup(x => x.GetUserId()).Returns(1);

        var request = new ChatRequest
        {
            Question = "Jaké jsou novinky u hasičů?"
        };

        var result = await chatService.AskAsync(request);

        chatConversationRepositoryMock.Verify(x => x.AddAsync(It.IsAny<ChatConversationEntity>()), Times.Once);
        chatMessageRepositoryMock.Verify(x => x.AddAsync(It.IsAny<ChatMessageEntity>()), Times.Exactly(2));
        chatAgentSessionRepositoryMock.Verify(x => x.AddAsync(It.IsAny<ChatAgentSessionEntity>()), Times.Once);
        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);

        Assert.True(result.IsSuccess);
        Assert.Equal("Test AI answer", result.Value.Answer);
    }

    [Fact]
    public async Task AskAsync_WhenQuestionIsEmpty_ReturnsValidationErrorAsync()
    {
        var request = new ChatRequest
        {
            Question = ""
        };

        var result = await chatService.AskAsync(request);

        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Never);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task AskAsync_WhenUserHasNoVerifiedIdentity_ReturnsUnauthorizedAsync()
    {
        userContextMock.Setup(x => x.IsAuthenticated()).Returns(false);
        userContextMock.Setup(x => x.GetAnonymousUserId()).Returns((Guid?)null);

        var request = new ChatRequest
        {
            Question = "Platná otázka"
        };

        var result = await chatService.AskAsync(request);

        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Never);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }
}
