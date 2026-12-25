using System.Security.Claims;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.UserContext;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.UserContext;

public interface IUserContext : IHttpUserContext
{
    bool IsInAnyRole(params UserRole[] roles);

    Guid? GetAnonymousUserId();

    string GetSessionId();

    OpenIddictRequest GetTokenRequest();

    AuthorizationLoginSubmission GetAuthorizationSubmission();

    ExternalAuthorizationResult GetExternalAuthorizationResult();

    Task<ClaimsPrincipal> GetTokenPrincipalAsync();
}
