using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Application.Services;

public class ChatService(IChatOptions chatOptions) : IChatService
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
            question = TruncateQueryPreservingSurrogatePairs(question, chatOptions.MaxQueryLength);
        }

        var result = await GenerateResponseAsync(question);

        if (result.IsSuccess)
        {
            result.Value.IsQuestionTruncated = isQuestionTruncated;
        }

        return result;
    }

    private static string TruncateQueryPreservingSurrogatePairs(string question, int maxLength)
    {
        var length = maxLength;

        if (char.IsHighSurrogate(question[length - 1]) && char.IsLowSurrogate(question[length]))
        {
            length--;
        }

        return question[..length];
    }

    private static Task<ApplicationResult<ChatResponse>> GenerateResponseAsync(string question)
    {
        // TODO
        return Task.FromResult<ApplicationResult<ChatResponse>>(ResultHelper.Unavailable("AI chat is not implemented yet."));
    }
}
