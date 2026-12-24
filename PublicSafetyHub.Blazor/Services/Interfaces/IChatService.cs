using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IChatService
{
    Task<ChatResponse> AskAsync(ChatRequest chatRequest);
}
