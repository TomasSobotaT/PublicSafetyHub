using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IChatService
{
    Task<ApplicationResult<ChatResponse>> AskAsync(ChatRequest chatRequest, CancellationToken cancellationToken);
}
