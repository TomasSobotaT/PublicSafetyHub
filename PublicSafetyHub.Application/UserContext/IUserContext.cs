using System.Security.Claims;
using OpenIddict.Abstractions;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.UserContext;

namespace PublicSafetyHub.Application.UserContext;

public interface IUserContext : IHttpUserContext
{
    bool HasApiAccess();

    string GetSessionId();

    OpenIddictRequest GetTokenRequest();

    AuthorizationLoginSubmission GetAuthorizationSubmission();

    Task<ClaimsPrincipal> GetTokenPrincipalAsync();
}
