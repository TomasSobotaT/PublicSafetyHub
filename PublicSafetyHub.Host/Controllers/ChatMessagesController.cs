using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Host.Auth;
using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Host.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/chat/conversations/{conversationId:guid}/messages")]
[AllowAnonymous]
[AnonymousUserIdentity]
public class ChatMessagesController(IChatMessageService chatMessageService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<ChatMessage>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetChatMessagesAsync(Guid conversationId, [FromQuery] FilteredRequest<ChatMessageFilter> filteredRequest)
    {
        var result = await chatMessageService.GetChatMessagesAsync(conversationId, filteredRequest);
        return result.ToActionResult();
    }
}
