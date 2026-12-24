using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.Blazor.BuilderExtensions;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Blazor.Services.Interfaces;
using PublicSafetyHub.Localization.Client.Chat;
using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Blazor.Services;

public sealed class ChatService([FromKeyedServices(DependencyInjectionExtension.AuthenticatedApiClient)] HttpClient httpClient, IStringLocalizer<ChatMessages> localizer) : IChatService
{
    private const string ChatEndpoint = "api/v1/chat";

    public async Task<ChatResponse> AskAsync(ChatRequest chatRequest)
    {
        ArgumentNullException.ThrowIfNull(chatRequest);

        using var response = await httpClient.PostAsJsonAsync(ChatEndpoint, chatRequest);

        if (!response.IsSuccessStatusCode)
        {
            var fallbackMessage = GetFallbackErrorMessage(response);
            await response.EnsureApiSuccessAsync(fallbackMessage);
        }

        var chatResponse = await response.Content.ReadFromJsonAsync<ChatResponse>();

        return chatResponse ?? throw new JsonException(localizer["Error_ResponseMissing"].Value);
    }

    private string GetFallbackErrorMessage(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            var retryAfterSeconds = response.GetRetryAfterSeconds();

            return retryAfterSeconds.HasValue
                ? localizer["Error_RateLimitedRetryAfter", retryAfterSeconds.Value].Value
                : localizer["Error_RateLimited"].Value;
        }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => localizer["Error_Unauthorized"].Value,
            HttpStatusCode.NotFound => localizer["Error_ConversationReset"].Value,
            HttpStatusCode.Conflict => localizer["Error_AlreadyProcessing"].Value,
            HttpStatusCode.ServiceUnavailable => localizer["Error_ServiceUnavailable"].Value,
            _ => localizer["Error_RequestFailed"].Value
        };
    }
}
