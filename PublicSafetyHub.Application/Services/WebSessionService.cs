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
    public async Task<string> CreateAsync(string protectedRefreshToken, string authorizationId, DateTimeOffset expiresAt)
    {
        var sessionId = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var sessionIdHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sessionId)));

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
}
