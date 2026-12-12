using Microsoft.AspNetCore;
using Microsoft.AspNetCore.DataProtection;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.OpenIddictAuth;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace PublicSafetyHub.Host.Auth;

public sealed class WebSessionHandler(IDataProtectionProvider dataProtectionProvider, IWebSessionService webSessionService) : IOpenIddictServerHandler<ProcessSignInContext>
{
    public static OpenIddictServerHandlerDescriptor Descriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<ProcessSignInContext>()
            .UseScopedHandler<WebSessionHandler>()
            .SetOrder(OpenIddictServerHandlers.AttachSignInParameters.Descriptor.Order + 500)
            .Build();

    public async ValueTask HandleAsync(ProcessSignInContext context)
    {
        if (!IsWebAuthorizationCodeExchange(context))
        {
            return;
        }

        var refreshToken = context.Response.RefreshToken;
        context.Response.RefreshToken = null;

        var authorizationId = context.RefreshTokenPrincipal?.GetAuthorizationId();
        var expiresAt = context.RefreshTokenPrincipal?.GetExpirationDate();
        var httpContext = context.Transaction.GetHttpRequest()?.HttpContext;

        if (httpContext is null || !HasWebSessionData(refreshToken, authorizationId, expiresAt))
        {
            context.Reject(OpenIddictConstants.Errors.InvalidGrant, "The web session could not be created.");
            return;
        }

        var protector = dataProtectionProvider.CreateProtector("PublicSafetyHub.WebSession.RefreshToken");
        var protectedRefreshToken = protector.Protect(refreshToken);
        var sessionId = await webSessionService.CreateAsync(protectedRefreshToken, authorizationId, expiresAt.Value);

        httpContext.Response.Cookies.Append("__Secure-PublicSafetyHub-WebSession", sessionId, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth/web",
            Expires = expiresAt.Value
        });
    }

    private static bool IsWebAuthorizationCodeExchange(ProcessSignInContext context)
    {
        return context.EndpointType == OpenIddictServerEndpointType.Token && context.Request.ClientId == AuthConstants.WebClientId && context.Request.IsAuthorizationCodeGrantType();
    }

    private static bool HasWebSessionData(string refreshToken, string authorizationId, DateTimeOffset? expiresAt)
    {
        return !string.IsNullOrWhiteSpace(refreshToken) && !string.IsNullOrWhiteSpace(authorizationId) && expiresAt.HasValue;
    }
}
