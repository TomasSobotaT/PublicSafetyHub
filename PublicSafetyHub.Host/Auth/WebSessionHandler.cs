using Microsoft.AspNetCore;
using Microsoft.AspNetCore.DataProtection;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.OpenIddictAuth;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace PublicSafetyHub.Host.Auth;

public sealed class WebSessionHandler(IDataProtectionProvider dataProtectionProvider, IWebSessionService webSessionService)
    : IOpenIddictServerHandler<ProcessSignInContext>, IOpenIddictServerHandler<ApplyTokenResponseContext>
{
    public static OpenIddictServerHandlerDescriptor Descriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<ProcessSignInContext>()
            .UseScopedHandler<WebSessionHandler>()
            .SetOrder(OpenIddictServerHandlers.AttachSignInParameters.Descriptor.Order + 500)
            .Build();

    public static OpenIddictServerHandlerDescriptor ResponseDescriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<ApplyTokenResponseContext>()
            .UseScopedHandler<WebSessionHandler>()
            .SetOrder(OpenIddictServerAspNetCoreHandlers.ProcessJsonResponse<ApplyTokenResponseContext>.Descriptor.Order - 500)
            .Build();

    public async ValueTask HandleAsync(ProcessSignInContext context)
    {
        if (!IsWebTokenExchange(context))
        {
            return;
        }

        var isRefresh = context.Request.IsRefreshTokenGrantType();
        var refreshToken = context.Response.RefreshToken;
        context.Response.RefreshToken = null;

        var authorizationId = context.RefreshTokenPrincipal?.GetAuthorizationId();
        var expiresAt = context.RefreshTokenPrincipal?.GetExpirationDate();
        var httpContext = context.Transaction.GetHttpRequest()?.HttpContext;

        if (httpContext is null || !HasWebSessionData(refreshToken, authorizationId, expiresAt))
        {
            var message = isRefresh ? "Invalid or expired web session." : "The web session could not be created.";
            context.Reject(OpenIddictConstants.Errors.InvalidGrant, message);
            return;
        }

        var protector = dataProtectionProvider.CreateProtector(WebSessionHttpHelper.TokenProtectionPurpose);
        var protectedRefreshToken = protector.Protect(refreshToken);
        var sessionId = isRefresh
            ? await RenewSessionAsync(httpContext.Request, protectedRefreshToken, authorizationId, expiresAt.Value)
            : await webSessionService.CreateWebSessionAsync(protectedRefreshToken, authorizationId, expiresAt.Value);

        if (sessionId is null)
        {
            context.Reject(OpenIddictConstants.Errors.InvalidGrant, "Invalid or expired web session.");
            return;
        }

        WebSessionHttpHelper.AppendSessionCookie(httpContext.Response, sessionId, expiresAt.Value);
    }

    public ValueTask HandleAsync(ApplyTokenResponseContext context)
    {
        return new ValueTask(webSessionService.CancelRefreshWebSessionAsync());
    }

    private async Task<string> RenewSessionAsync(HttpRequest request, string protectedRefreshToken, string authorizationId, DateTimeOffset expiresAt)
    {
        var sessionId = request.Cookies[WebSessionHttpHelper.CookieName];
        var refreshCompleted = await webSessionService.CompleteRefreshWebSessionAsync(protectedRefreshToken, authorizationId, expiresAt);
        return refreshCompleted ? sessionId : null;
    }

    private bool IsWebTokenExchange(ProcessSignInContext context)
    {
        return context.EndpointType == OpenIddictServerEndpointType.Token &&
            context.Request.ClientId == AuthConstants.WebClientId &&
            (context.Request.IsAuthorizationCodeGrantType() || (context.Request.IsRefreshTokenGrantType() && webSessionService.HasPendingRefresh));
    }

    private static bool HasWebSessionData(string refreshToken, string authorizationId, DateTimeOffset? expiresAt)
    {
        return !string.IsNullOrWhiteSpace(refreshToken) && !string.IsNullOrWhiteSpace(authorizationId) && expiresAt.HasValue;
    }
}
