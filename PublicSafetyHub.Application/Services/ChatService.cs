using PublicSafetyHub.AI.Agents.Interfaces;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Helpers;
using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Application.Services;

public class ChatService(IChatOptions chatOptions, ISearchAgent searchAgent) : IChatService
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

        var result = await GenerateResponseAsync(question);

        if (result.IsSuccess)
        {
            result.Value.IsQuestionTruncated = isQuestionTruncated;
        }

        return result;
    }

    private async Task<ApplicationResult<ChatResponse>> GenerateResponseAsync(string question)
    {
        var agent = searchAgent.CreateAgent();
        var response = await agent.RunAsync(question);

        return new ChatResponse
        {
            Answer = response.Text,
        };
    }
}
