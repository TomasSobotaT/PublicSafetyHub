using System.Security.Cryptography;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.DataProtection;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.OpenIddictAuth;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace PublicSafetyHub.Host.Auth;

public sealed class WebSessionRefreshRequestHandler(IAuthOptions authOptions, IDataProtectionProvider dataProtectionProvider,
    IWebSessionService webSessionService) : IOpenIddictServerHandler<ExtractTokenRequestContext>
{
    public static OpenIddictServerHandlerDescriptor Descriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<ExtractTokenRequestContext>()
            .UseScopedHandler<WebSessionRefreshRequestHandler>()
            .SetOrder(OpenIddictServerAspNetCoreHandlers.ExtractBasicAuthenticationCredentials<ExtractTokenRequestContext>.Descriptor.Order + 500)
            .Build();

    public async ValueTask HandleAsync(ExtractTokenRequestContext context)
    {
        var httpRequest = context.Transaction.GetHttpRequest();

        if (httpRequest is null || !WebSessionHttpHelper.IsRefreshPath(httpRequest.Path))
        {
            return;
        }

        if (!IsValidRefreshRequest(httpRequest, context.Request))
        {
            context.Reject(OpenIddictConstants.Errors.InvalidRequest, "Invalid web session refresh request.");
            return;
        }

        var sessionId = WebSessionHttpHelper.GetSessionId(httpRequest);

        if (string.IsNullOrWhiteSpace(sessionId))
        {
            var response = httpRequest.HttpContext.Response;
            response.StatusCode = StatusCodes.Status204NoContent;
            response.Headers.CacheControl = "no-store";
            context.HandleRequest();
            return;
        }

        var protectedRefreshToken = await webSessionService.StartRefreshWebSessionAsync(sessionId);

        if (protectedRefreshToken is null)
        {
            context.Reject(OpenIddictConstants.Errors.InvalidGrant, "Invalid or expired web session.");
            return;
        }

        var protector = dataProtectionProvider.CreateProtector(WebSessionHttpHelper.TokenProtectionPurpose);

        string refreshToken;
        try
        {
            refreshToken = protector.Unprotect(protectedRefreshToken);
        }
        catch (CryptographicException)
        {
            context.Reject(OpenIddictConstants.Errors.InvalidGrant, "Invalid or expired web session.");
            return;
        }

        context.Request = new OpenIddictRequest
        {
            ClientId = AuthConstants.WebClientId,
            GrantType = OpenIddictConstants.GrantTypes.RefreshToken,
            RefreshToken = refreshToken
        };
    }

    private bool IsValidRefreshRequest(HttpRequest httpRequest, OpenIddictRequest request)
    {
        return WebSessionHttpHelper.HasTrustedOrigin(httpRequest, authOptions.Issuer) &&
            !httpRequest.QueryString.HasValue && !httpRequest.Headers.ContainsKey("Authorization") &&
            request is not null && request.GetParameters().Count == 0;
    }
}
