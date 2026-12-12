namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IWebSessionService
{
    Task<string> CreateAsync(string protectedRefreshToken, string authorizationId, DateTimeOffset expiresAt);
}
