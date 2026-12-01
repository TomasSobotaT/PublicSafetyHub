using Microsoft.Extensions.DependencyInjection;
using PublicSafetyHub.AI.Agents.Interfaces;
using PublicSafetyHub.AI.Tools.Interfaces;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Constants;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Core.Helpers;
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
    IUserContext userContext)
    : IChatService
{
    public async Task<ApplicationResult<ChatResponse>> AskAsync(ChatRequest chatRequest)
    {
        if (chatRequest is null || string.IsNullOrWhiteSpace(chatRequest.Question))
        {
            return ResultHelper.Validation("Question is required.");
        }

        var question = chatRequest.Question.Trim();
        var isQuestionTruncated = question.Length > chatOptions.MaxQueryLength;

        if (isQuestionTruncated)
        {
            question = TextHelper.TruncatePreservingSurrogatePairs(question, chatOptions.MaxQueryLength);
        }

        var result = await GenerateAgentResponseAsync(question);

        if (result.IsSuccess)
        {
            result.Value.IsQuestionTruncated = isQuestionTruncated;
        }

        return result;
    }

    private async Task<ApplicationResult<ChatResponse>> GenerateAgentResponseAsync(string question)
    {
        var allowWebSearch = userContext.IsInAnyRole(UserRole.PowerUser, UserRole.Admin);
        var mainAgentTools = new List<IAgentTool> { articleSearchTool, documentSearchTool };
        var internalAgentTool = internalAgent.CreateAgentAsTool([emailTool, articleStatisticsTool], allowWebSearch: false);

        if (userContext.IsInAnyRole(UserRole.PowerUser, UserRole.Admin))
        {
            mainAgentTools.Add(internalAgentTool);
        }

        var mainAgent = searchAgent.CreateAgent(mainAgentTools, allowWebSearch);
        var response = await mainAgent.RunAsync(question);

        return new ChatResponse
        {
            Answer = response.Text,
        };
    }
}
