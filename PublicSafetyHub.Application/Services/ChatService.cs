using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Api;
using System.ClientModel;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.Agents.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using PublicSafetyHub.AI.AIModels.ArticleSearch;
using PublicSafetyHub.AI.AIModels.DocumentSearch;
using PublicSafetyHub.AI.Agents.Interfaces;
using PublicSafetyHub.AI.Tools.Interfaces;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Constants;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Core.Helpers;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Models.Chat;
using ChatResponse = PublicSafetyHub.Models.Chat.ChatResponse;

namespace PublicSafetyHub.Application.Services;

public class ChatService(
    [FromKeyedServices(AgentNames.SearchAgent)] IAgent searchAgent,
    [FromKeyedServices(AgentNames.InternalAgent)] IAgent internalAgent,
    IChatOptions chatOptions,
    IArticleSearchTool articleSearchTool,
    IArticleStatisticsTool articleStatisticsTool,
    IDocumentSearchTool documentSearchTool,
    IEmailTool emailTool,
    IUserContext userContext,
    IChatConversationRepository chatConversationRepository,
    IChatMessageRepository chatMessageRepository,
    IChatAgentSessionRepository chatAgentSessionRepository,
    IUnitOfWork unitOfWork,
    IAiLimitService aiLimitService,
    PartitionedRateLimiter<Guid> conversationRunLimiter,
    IOpenAiOptions openAiOptions,
    ILogger<ChatService> logger,
    IStringLocalizer<ApiMessages> localizer)
    : IChatService
{
    public async Task<ApplicationResult<ChatResponse>> AskAsync(ChatRequest chatRequest, CancellationToken cancellationToken)
    {
        if (chatRequest is null || string.IsNullOrWhiteSpace(chatRequest.Question))
        {
            return ResultHelper.Validation(localizer["Chat_QuestionRequired"]);
        }

        if (chatRequest.ConversationId == Guid.Empty)
        {
            return ResultHelper.Validation(localizer["Chat_IdEmpty"]);
        }

        if (!TryGetConversationOwner(out var userId, out var anonymousOwnerId))
        {
            return ResultHelper.Unauthorized(localizer["Chat_OwnerRequired"]);
        }

        var question = chatRequest.Question.Trim();
        var isQuestionTruncated = question.Length > chatOptions.MaxQueryLength;

        if (isQuestionTruncated)
        {
            question = TextHelper.TruncatePreservingSurrogatePairs(question, chatOptions.MaxQueryLength);
        }

        var conversationId = chatRequest.ConversationId ?? Guid.CreateVersion7();
        var isNewConversation = !chatRequest.ConversationId.HasValue;
        var conversationResult = await GetConversationAsync(conversationId, isNewConversation, question, userId, anonymousOwnerId);

        if (!conversationResult.IsSuccess)
        {
            return conversationResult.Error;
        }

        using var conversationRunLease = await conversationRunLimiter.AcquireAsync(conversationId);

        if (!conversationRunLease.IsAcquired)
        {
            return ResultHelper.Conflict(localizer["Chat_AlreadyProcessing"]);
        }

        if (!IsChatConfigured())
        {
            return ResultHelper.Unavailable(localizer["Chat_Unavailable"]);
        }

        var lastSequence = await chatMessageRepository.GetLastChatMessageSequenceAsync(conversationId);
        var storedSession = await chatAgentSessionRepository.GetChatAgentSessionAsync(conversationId, AgentNames.SearchAgent);

        var mainAgent = CreateMainAgent();
        var session = await RestoreSessionAsync(mainAgent, storedSession);
        var chatLimit = aiLimitService.TryConsumeAiLimit(AiFeature.Chat);

        if (!chatLimit.IsAllowed)
        {
            return chatLimit.ToApplicationError(localizer);
        }

        AgentResponse response;

        try
        {
            response = await mainAgent.RunAsync(question, session, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (exception is ClientResultException or HttpRequestException or TimeoutException)
        {
            logger.LogError(exception, "Chat provider request failed.");
            return ResultHelper.Unavailable(localizer["Chat_Unavailable"]);
        }

        if (string.IsNullOrWhiteSpace(response.Text))
        {
            return ResultHelper.Unavailable(localizer["Chat_NoAnswer"]);
        }

        var sources = GetChatSources(response);
        var sessionState = await mainAgent.SerializeSessionAsync(session);

        return await SaveChatMessagesAndAgentSessionAsync(conversationResult.Value, storedSession, isNewConversation, sessionState.GetRawText(), question, response.Text, sources, lastSequence, isQuestionTruncated);
    }

    private AIAgent CreateMainAgent()
    {
        var allowWebSearch = userContext.IsInAnyRole(UserRole.PowerUser, UserRole.Admin);
        var mainAgentTools = new List<IAgentTool> { articleSearchTool, documentSearchTool };

        if (userContext.IsInAnyRole(UserRole.PowerUser, UserRole.Admin))
        {
            var internalAgentTool = internalAgent.CreateAgentAsTool([emailTool, articleStatisticsTool], allowWebSearch: false);
            mainAgentTools.Add(internalAgentTool);
        }

        return searchAgent.CreateAgent(mainAgentTools, allowWebSearch);
    }

    private bool TryGetConversationOwner(out int? userId, out Guid? anonymousOwnerId)
    {
        var isAuthenticated = userContext.IsAuthenticated();
        userId = isAuthenticated ? userContext.GetUserId() : null;
        anonymousOwnerId = isAuthenticated ? null : userContext.GetAnonymousUserId();

        return userId.HasValue || anonymousOwnerId.HasValue;
    }

    private bool IsChatConfigured()
    {
        return !string.IsNullOrWhiteSpace(openAiOptions.ApiKey) && !string.IsNullOrWhiteSpace(openAiOptions.ChatModel);
    }

    private async Task<ApplicationResult<ChatConversationEntity>> GetConversationAsync(Guid conversationId, bool isNewConversation, string question, int? userId, Guid? anonymousOwnerId)
    {
        if (isNewConversation)
        {
            return new ChatConversationEntity
            {
                Id = conversationId,
                UserId = userId,
                AnonymousOwnerId = anonymousOwnerId,
                Title = TextHelper.TruncatePreservingSurrogatePairs(question, 200),
            };
        }

        var conversation = await chatConversationRepository.GetAsync(conversationId);

        var ownsConversation = conversation is not null && (userId.HasValue
            ? conversation.UserId == userId.Value && !conversation.AnonymousOwnerId.HasValue
            : anonymousOwnerId.HasValue && !conversation.UserId.HasValue && conversation.AnonymousOwnerId == anonymousOwnerId.Value);

        if (!ownsConversation)
        {
            return ResultHelper.NotFound(localizer["Chat_NotFound"]);
        }

        return conversation;
    }

    private async Task<ChatResponse> SaveChatMessagesAndAgentSessionAsync(
        ChatConversationEntity conversation,
        ChatAgentSessionEntity storedSession,
        bool isNewConversation,
        string stateJson,
        string question,
        string answer,
        IReadOnlyList<ChatSource> sources,
        long lastSequence,
        bool isQuestionTruncated)
    {
        if (isNewConversation)
        {
            await chatConversationRepository.AddAsync(conversation);
        }
        else
        {
            chatConversationRepository.Update(conversation);
        }

        var questionMessage = CreateMessage(conversation.Id, checked(lastSequence + 1), ChatMessageRole.User, question);
        var answerMessage = CreateMessage(conversation.Id, checked(lastSequence + 2), ChatMessageRole.Assistant, answer);

        answerMessage.SourcesJson = sources.Count == 0 ? null : JsonSerializer.Serialize(sources, JsonSerializerOptions.Web);

        await chatMessageRepository.AddAsync(questionMessage);
        await chatMessageRepository.AddAsync(answerMessage);

        if (storedSession is null)
        {
            await chatAgentSessionRepository.AddAsync(new ChatAgentSessionEntity
            {
                Id = Guid.CreateVersion7(),
                ConversationId = conversation.Id,
                AgentName = AgentNames.SearchAgent,
                StateJson = stateJson,
            });
        }
        else
        {
            storedSession.StateJson = stateJson;
            chatAgentSessionRepository.Update(storedSession);
        }

        await unitOfWork.SaveChangesAsync();

        return new ChatResponse
        {
            ConversationId = conversation.Id,
            QuestionMessageId = questionMessage.Id,
            QuestionSequence = questionMessage.Sequence,
            AnswerMessageId = answerMessage.Id,
            AnswerSequence = answerMessage.Sequence,
            Answer = answer,
            Sources = sources,
            IsQuestionTruncated = isQuestionTruncated,
        };
    }

    private static async Task<AgentSession> RestoreSessionAsync(AIAgent agent, ChatAgentSessionEntity storedSession)
    {
        if (storedSession is null)
        {
            return await agent.CreateSessionAsync();
        }

        var serializedSession = JsonSerializer.Deserialize<JsonElement>(storedSession.StateJson);

        return await agent.DeserializeSessionAsync(serializedSession);
    }

    private static IReadOnlyList<ChatSource> GetChatSources(AgentResponse response)
    {
        var sources = new List<ChatSource>();
        var sourceUrls = new HashSet<string>(StringComparer.Ordinal);
        var toolNameCallIdDictionary = new Dictionary<string, string>(StringComparer.Ordinal);

        var responseContents = response.Messages
            .SelectMany(message => message.Contents)
            .ToList();

        foreach (var functionCallContent in responseContents.OfType<FunctionCallContent>())
        {
            toolNameCallIdDictionary.TryAdd(functionCallContent.CallId, functionCallContent.Name);
        }

        foreach (var content in responseContents)
        {
            if (content.Annotations is not null)
            {
                foreach (var citation in content.Annotations.OfType<CitationAnnotation>())
                {
                    AddChatSource(sources, sourceUrls, citation.Title, citation.Url?.ToString());
                }
            }

            if (content is not FunctionResultContent functionResult || functionResult.Exception is not null)
            {
                continue;
            }

            if (functionResult.Result is not JsonElement sourceResult || sourceResult.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            if (toolNameCallIdDictionary.TryGetValue(functionResult.CallId, out var toolName))
            {
                AddSearchChatSources(sources, sourceUrls, toolName, sourceResult);
            }
        }

        return sources;
    }

    private static void AddSearchChatSources(List<ChatSource> sources, HashSet<string> sourceUrls, string toolName, JsonElement result)
    {
        switch (toolName)
        {
            case "SearchArticles":
                var articleSearch = result.Deserialize<ArticleSearchResponse>(AIJsonUtilities.DefaultOptions);

                if (articleSearch?.Error is null && articleSearch?.Articles is not null)
                {
                    foreach (var article in articleSearch.Articles)
                    {
                        AddChatSource(sources, sourceUrls, article.Title, article.Url);
                    }
                }

                break;

            case "SearchDocuments":
                var documentSearch = result.Deserialize<DocumentSearchResponse>(AIJsonUtilities.DefaultOptions);

                if (documentSearch?.Error is null && documentSearch?.Documents is not null)
                {
                    foreach (var document in documentSearch.Documents)
                    {
                        AddChatSource(sources, sourceUrls, document.Title, document.Url);
                    }
                }

                break;
        }
    }

    private static void AddChatSource(List<ChatSource> sources, HashSet<string> sourceUrls, string title, string url)
    {
        if (!UrlHelper.TryCreateHttpUri(url?.Trim(), out var sourceUri))
        {
            return;
        }

        if (!sourceUrls.Add(sourceUri.AbsoluteUri))
        {
            return;
        }

        sources.Add(new ChatSource
        {
            Title = string.IsNullOrWhiteSpace(title) ? sourceUri.Host : title.Trim(),
            Url = url.Trim(),
        });
    }

    private static ChatMessageEntity CreateMessage(Guid conversationId, long sequence, ChatMessageRole role, string content)
    {
        return new ChatMessageEntity
        {
            Id = Guid.CreateVersion7(),
            ConversationId = conversationId,
            Sequence = sequence,
            Role = role,
            Content = content,
        };
    }
}
