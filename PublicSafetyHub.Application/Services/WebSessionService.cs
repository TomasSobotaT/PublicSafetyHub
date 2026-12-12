using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;

namespace PublicSafetyHub.Application.Services;

public class WebSessionService(IWebSessionRepository webSessionRepository, IUnitOfWork unitOfWork) : IWebSessionService
{
    private WebSessionEntity refreshingSessionEntity;

    public bool HasPendingRefresh => refreshingSessionEntity is not null;

    public async Task<string> CreateWebSessionAsync(string protectedRefreshToken, string authorizationId, DateTimeOffset expiresAt)
    {
        var sessionId = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var sessionIdHash = HashSessionId(sessionId);

        await webSessionRepository.AddAsync(new WebSessionEntity
        {
            SessionIdHash = sessionIdHash,
            ProtectedRefreshToken = protectedRefreshToken,
            AuthorizationId = authorizationId,
            ExpiresAt = expiresAt.UtcDateTime
        });

        await unitOfWork.SaveChangesAsync();

        return sessionId;
    }

    public async Task<string> StartRefreshWebSessionAsync(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        await unitOfWork.BeginTransactionAsync();
        var webSessionEntity = await webSessionRepository.GetBySessionIdHashForUpdateAsync(HashSessionId(sessionId));

        if (!CanRefreshWebSession(webSessionEntity))
        {
            await unitOfWork.RollbackTransactionAsync();
            return null;
        }

        refreshingSessionEntity = webSessionEntity;
        return webSessionEntity.ProtectedRefreshToken;
    }

    public async Task<bool> CompleteRefreshWebSessionAsync(string protectedRefreshToken, string authorizationId, DateTimeOffset expiresAt)
    {
        if (refreshingSessionEntity is null || refreshingSessionEntity.AuthorizationId != authorizationId)
        {
            return false;
        }

        refreshingSessionEntity.ProtectedRefreshToken = protectedRefreshToken;
        refreshingSessionEntity.ExpiresAt = expiresAt.UtcDateTime;

        await unitOfWork.CommitTransactionAsync();
        refreshingSessionEntity = null;

        return true;
    }

    public async Task CancelRefreshWebSessionAsync()
    {
        if (!HasPendingRefresh)
        {
            return;
        }

        await unitOfWork.RollbackTransactionAsync();
        refreshingSessionEntity = null;
    }

    private static bool CanRefreshWebSession(WebSessionEntity webSession)
    {
        return webSession is not null && webSession.ExpiresAt > DateTime.UtcNow && !string.IsNullOrWhiteSpace(webSession.ProtectedRefreshToken);
    }

    private static string HashSessionId(string sessionId)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sessionId)));
    }
}
