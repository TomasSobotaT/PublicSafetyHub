using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.Agents.AI;
using Microsoft.Extensions.DependencyInjection;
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
    PartitionedRateLimiter<Guid> conversationRunLimiter)
    : IChatService
{
    public async Task<ApplicationResult<ChatResponse>> AskAsync(ChatRequest chatRequest)
    {
        if (chatRequest is null || string.IsNullOrWhiteSpace(chatRequest.Question))
        {
            return ResultHelper.Validation("Question is required.");
        }

        if (chatRequest.ConversationId == Guid.Empty)
        {
            return ResultHelper.Validation("ConversationId must not be empty.");
        }

        if (!TryGetConversationOwner(out var userId, out var anonymousOwnerId))
        {
            return ResultHelper.Unauthorized("A verified conversation owner is required.");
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
            return ResultHelper.Conflict("This conversation is already processing a question. Wait for it to finish.");
        }

        var lastSequence = await chatMessageRepository.GetLastChatMessageSequenceAsync(conversationId);
        var storedSession = await chatAgentSessionRepository.GetChatAgentSessionAsync(conversationId, AgentNames.SearchAgent);

        var mainAgent = CreateMainAgent();
        var session = await RestoreSessionAsync(mainAgent, storedSession);
        var response = await mainAgent.RunAsync(question, session);

        if (string.IsNullOrWhiteSpace(response.Text))
        {
            return ResultHelper.Unavailable("The agent did not return an answer.");
        }

        var sessionState = await mainAgent.SerializeSessionAsync(session);

        return await SaveChatMessagesAndAgentSessionAsync(conversationResult.Value, storedSession, isNewConversation, sessionState.GetRawText(), question, response.Text, lastSequence, isQuestionTruncated);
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
            return ResultHelper.NotFound("Conversation was not found.");
        }

        return conversation;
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

    private async Task<ChatResponse> SaveChatMessagesAndAgentSessionAsync(
        ChatConversationEntity conversation,
        ChatAgentSessionEntity storedSession,
        bool isNewConversation,
        string stateJson,
        string question,
        string answer,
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
            IsQuestionTruncated = isQuestionTruncated,
        };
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
