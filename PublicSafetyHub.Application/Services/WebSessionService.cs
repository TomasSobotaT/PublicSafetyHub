using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Auth;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;

namespace PublicSafetyHub.Application.Services;

public class WebSessionService(
    IOpenIddictAuthorizationManager authorizationManager,
    IWebSessionRepository webSessionRepository,
    IOpenIddictTokenManager tokenManager,
    IUnitOfWork unitOfWork, IStringLocalizer<AuthMessages> localizer)
    : IWebSessionService
{
    private WebSessionEntity refreshingSessionEntity;

    public bool HasPendingRefresh => refreshingSessionEntity is not null;

    public async Task<string> CreateWebSessionAsync(string protectedRefreshToken, string authorizationId, DateTimeOffset expiresAt)
    {
        var sessionId = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

        await webSessionRepository.AddAsync(new WebSessionEntity
        {
            SessionIdHash = GetHashSessionId(sessionId),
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

        var sessionIdHash = GetHashSessionId(sessionId);
        var webSessionEntity = await webSessionRepository.GetBySessionIdHashForUpdateAsync(sessionIdHash);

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

    public async Task<ApplicationResult<NoValueResult>> LogoutWebSessionAsync(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return NoValueResult.Value;
        }

        await unitOfWork.BeginTransactionAsync();

        var sessionIdHash = GetHashSessionId(sessionId);
        var webSessionEntity = await webSessionRepository.GetBySessionIdHashForUpdateAsync(sessionIdHash);

        if (webSessionEntity is null)
        {
            await unitOfWork.RollbackTransactionAsync();
            return NoValueResult.Value;
        }

        var authorizationId = webSessionEntity.AuthorizationId;
        var authorization = await authorizationManager.FindByIdAsync(authorizationId);

        if (authorization is not null && !await authorizationManager.TryRevokeAsync(authorization))
        {
            await unitOfWork.RollbackTransactionAsync();
            return ResultHelper.Conflict(localizer["Session_Changed"]);
        }

        await tokenManager.RevokeByAuthorizationIdAsync(authorizationId);

        webSessionRepository.Delete(webSessionEntity);
        await unitOfWork.CommitTransactionAsync();

        return NoValueResult.Value;
    }

    private static bool CanRefreshWebSession(WebSessionEntity webSession)
    {
        return webSession is not null && webSession.ExpiresAt > DateTime.UtcNow && !string.IsNullOrWhiteSpace(webSession.ProtectedRefreshToken);
    }

    private static string GetHashSessionId(string sessionId)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sessionId)));
    }
}
