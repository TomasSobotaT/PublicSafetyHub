using PublicSafetyHub.Localization.Server.Api;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PublicSafetyHub.AI.AIModels.ArticleSearch;
using PublicSafetyHub.AI.Agents.Interfaces;
using PublicSafetyHub.AI.Tools.Interfaces;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Models.Chat;
using Xunit;
using AiChatMessage = Microsoft.Extensions.AI.ChatMessage;
using AiChatOptions = Microsoft.Extensions.AI.ChatOptions;
using AiChatResponse = Microsoft.Extensions.AI.ChatResponse;

namespace PublicSafetyHub.Test.Unit.Services;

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

        var aiLimitServiceMock = new Mock<IAiLimitService>();
        aiLimitServiceMock.Setup(x => x.TryConsumeAiLimit(AiFeature.Chat))
            .Returns(new AiLimitResult(AiLimitDecision.Allowed));

        var openAiOptionsMock = new Mock<IOpenAiOptions>();
        openAiOptionsMock.SetupGet(x => x.ApiKey).Returns("test-key");
        openAiOptionsMock.SetupGet(x => x.ChatModel).Returns("test-model");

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
            aiLimitServiceMock.Object,
            conversationRunLimiter,
            openAiOptionsMock.Object,
            NullLogger<ChatService>.Instance,
            TestLocalizer.Create<ApiMessages>());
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

        var result = await chatService.AskAsync(request, CancellationToken.None);

        chatConversationRepositoryMock.Verify(x => x.AddAsync(It.IsAny<ChatConversationEntity>()), Times.Once);
        chatMessageRepositoryMock.Verify(x => x.AddAsync(It.IsAny<ChatMessageEntity>()), Times.Exactly(2));
        chatAgentSessionRepositoryMock.Verify(x => x.AddAsync(It.IsAny<ChatAgentSessionEntity>()), Times.Once);
        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);

        Assert.True(result.IsSuccess);
        Assert.Equal("Test AI answer", result.Value.Answer);
    }

    [Fact]
    public async Task AskAsync_WhenToolResultAndCitationShareUrl_ReturnsUniqueSourcesAndSavesThemWithAnswerAsync()
    {
        const string sharedUrl = "https://example.com/articles/1";
        const string toolOnlyUrl = "https://example.com/articles/2";
        const string callId = "search-articles";

        var searchResult = new ArticleSearchResponse
        {
            Articles =
            [
                new SearchArticle { Title = "Test Article", Url = sharedUrl },
                new SearchArticle { Title = "Another Article", Url = toolOnlyUrl }
            ]
        };

        var answer = new TextContent("Test AI answer")
        {
            Annotations = [new CitationAnnotation { Title = "Test Citation", Url = new Uri(sharedUrl) }]
        };

        var response = new AiChatMessage(ChatRole.Assistant,
        [
            answer,
            new FunctionCallContent(callId, "SearchArticles"),
            new FunctionResultContent(callId, JsonSerializer.SerializeToElement(searchResult, AIJsonUtilities.DefaultOptions))
        ]);

        var chatClientMock = new Mock<IChatClient>();
        chatClientMock
            .Setup(x => x.GetResponseAsync(It.IsAny<IEnumerable<AiChatMessage>>(), It.IsAny<AiChatOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiChatResponse(response));

        searchAgentMock
            .Setup(x => x.CreateAgent(It.IsAny<IEnumerable<IAgentTool>>(), It.IsAny<bool>()))
            .Returns(new ChatClientAgent(chatClientMock.Object));

        chatOptionsMock.SetupGet(x => x.MaxQueryLength).Returns(16000);
        userContextMock.Setup(x => x.IsAuthenticated()).Returns(true);
        userContextMock.Setup(x => x.GetUserId()).Returns(1);

        var savedMessages = new List<ChatMessageEntity>();
        chatMessageRepositoryMock.Setup(x => x.AddAsync(It.IsAny<ChatMessageEntity>()))
            .Callback<ChatMessageEntity>(savedMessages.Add)
            .Returns(Task.CompletedTask);

        var request = new ChatRequest
        {
            Question = "Jaké jsou novinky u hasičů?"
        };

        var result = await chatService.AskAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Sources.Count);

        var sharedSource = Assert.Single(result.Value.Sources, source => source.Url == sharedUrl);
        Assert.Equal("Test Citation", sharedSource.Title);
        Assert.Contains(result.Value.Sources, source => source.Url == toolOnlyUrl);

        var savedQuestion = Assert.Single(savedMessages, message => message.Role == ChatMessageRole.User);
        var savedAnswer = Assert.Single(savedMessages, message => message.Role == ChatMessageRole.Assistant);

        Assert.Null(savedQuestion.SourcesJson);
        Assert.Equal(result.Value.AnswerMessageId, savedAnswer.Id);

        var savedSources = JsonSerializer.Deserialize<List<ChatSource>>(savedAnswer.SourcesJson, JsonSerializerOptions.Web);

        Assert.Equal(result.Value.Sources.Select(source => (source.Title, source.Url)), savedSources.Select(source => (source.Title, source.Url)));

        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task AskAsync_WhenQuestionIsEmpty_ReturnsValidationErrorAsync()
    {
        var request = new ChatRequest
        {
            Question = ""
        };

        var result = await chatService.AskAsync(request, CancellationToken.None);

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

        var result = await chatService.AskAsync(request, CancellationToken.None);

        unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Never);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }
}
