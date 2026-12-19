using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Api;
using AutoMapper;
using FluentValidation;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Core.Specifications;
using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Application.Services;

public class ChatMessageService(
    IChatConversationRepository chatConversationRepository,
    IChatMessageRepository chatMessageRepository,
    IUserContext userContext,
    IMapper mapper,
    IValidator<PaginationRequest> paginationRequestValidator,
    IValidator<ChatMessageFilter> chatMessageFilterValidator, IStringLocalizer<ApiMessages> localizer)
    : IChatMessageService
{
    public async Task<ApplicationResult<PagedResult<ChatMessage>>> GetChatMessagesAsync(Guid conversationId, FilteredRequest<ChatMessageFilter> filteredRequest)
    {
        if (!TryGetConversationOwner(out var userId, out var anonymousOwnerId))
        {
            return ResultHelper.Unauthorized(localizer["Chat_OwnerRequired"]);
        }

        if (conversationId == Guid.Empty || filteredRequest is null)
        {
            return ResultHelper.Validation(localizer["Chat_IdAndPaginationRequired"]);
        }

        var paginationValidation = await paginationRequestValidator.ValidateAsync(filteredRequest);

        if (!paginationValidation.IsValid)
        {
            return ResultHelper.Validation(paginationValidation.Errors[0].ErrorMessage);
        }

        if (filteredRequest.Filter is not null)
        {
            var filterValidation = await chatMessageFilterValidator.ValidateAsync(filteredRequest.Filter);

            if (!filterValidation.IsValid)
            {
                return ResultHelper.Validation(filterValidation.Errors[0].ErrorMessage);
            }
        }

        var ownershipError = await ValidateConversationOwnerAsync(conversationId, userId, anonymousOwnerId);

        if (ownershipError is not null)
        {
            return ownershipError;
        }

        var specification = CreateSpecification(filteredRequest.Filter, conversationId, userId, anonymousOwnerId);

        var messages = await chatMessageRepository.GetPagedAsync(specification, filteredRequest);

        return mapper.Map<PagedResult<ChatMessage>>(messages);
    }

    private bool TryGetConversationOwner(out int? userId, out Guid? anonymousOwnerId)
    {
        var isAuthenticated = userContext.IsAuthenticated();
        userId = isAuthenticated ? userContext.GetUserId() : null;
        anonymousOwnerId = isAuthenticated ? null : userContext.GetAnonymousUserId();

        return userId.HasValue || anonymousOwnerId.HasValue;
    }

    private async Task<ApplicationError> ValidateConversationOwnerAsync(Guid conversationId, int? userId, Guid? anonymousOwnerId)
    {
        var conversation = await chatConversationRepository.GetAsync(conversationId);

        var ownsConversation = conversation is not null && (userId.HasValue
            ? conversation.UserId == userId.Value && !conversation.AnonymousOwnerId.HasValue
            : anonymousOwnerId.HasValue && !conversation.UserId.HasValue && conversation.AnonymousOwnerId == anonymousOwnerId.Value);

        if (!ownsConversation)
        {
            return ResultHelper.NotFound(localizer["Chat_NotFound"]);
        }

        return null;
    }

    private ChatMessageSpecification CreateSpecification(ChatMessageFilter filter, Guid conversationId, int? userId, Guid? anonymousOwnerId)
    {
        var specification = filter is null ? new ChatMessageSpecification() : mapper.Map<ChatMessageSpecification>(filter);

        specification.ConversationId = conversationId;
        specification.UserId = userId;
        specification.AnonymousOwnerId = anonymousOwnerId;

        return specification;
    }
}
