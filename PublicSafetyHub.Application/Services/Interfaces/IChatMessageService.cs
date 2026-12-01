using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IChatMessageService
{
    Task<ApplicationResult<PagedResult<ChatMessage>>> GetChatMessagesAsync(Guid conversationId, FilteredRequest<ChatMessageFilter> filteredRequest);
}
