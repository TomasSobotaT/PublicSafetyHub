namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IWebSessionService
{
    bool HasPendingRefresh { get; }

    Task<string> CreateWebSessionAsync(string protectedRefreshToken, string authorizationId, DateTimeOffset expiresAt);

    Task<string> StartRefreshWebSessionAsync(string sessionId);

    Task<bool> CompleteRefreshWebSessionAsync(string protectedRefreshToken, string authorizationId, DateTimeOffset expiresAt);

    Task CancelRefreshWebSessionAsync();
}
