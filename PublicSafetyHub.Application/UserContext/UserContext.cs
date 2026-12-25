using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.UserContext;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Models.Users;

namespace PublicSafetyHub.Application.UserContext;

public class UserContext(IHttpContextAccessor httpContextAccessor) : HttpUserContext(httpContextAccessor), IUserContext
{
    public Guid? GetAnonymousUserId()
    {
        return HttpContext?.Features.Get<AnonymousUserIdentity>()?.UserId;
    }

    public bool IsInAnyRole(params UserRole[] roles)
    {
        var principal = HttpContext?.User;
        return principal?.Identity?.IsAuthenticated == true && roles is not null && roles.Any(role => principal.IsInRole(role.ToString()));
    }

    public string GetSessionId()
    {
        return HttpContext?.User.GetAuthorizationId();
    }

    public OpenIddictRequest GetTokenRequest()
    {
        return GetHttpContext().GetOpenIddictServerRequest() ?? throw new InvalidOperationException("The OAuth request is not available.");
    }

    public AuthorizationLoginSubmission GetAuthorizationSubmission()
    {
        return GetHttpContext().Items.TryGetValue(typeof(AuthorizationLoginSubmission), out var value) ? value as AuthorizationLoginSubmission : null;
    }

    public ExternalAuthorizationResult GetExternalAuthorizationResult()
    {
        return GetHttpContext().Items.TryGetValue(typeof(ExternalAuthorizationResult), out var value) ? value as ExternalAuthorizationResult : null;
    }

    public async Task<ClaimsPrincipal> GetTokenPrincipalAsync()
    {
        var authentication = await GetHttpContext().AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        return authentication.Succeeded ? authentication.Principal : null;
    }
}
