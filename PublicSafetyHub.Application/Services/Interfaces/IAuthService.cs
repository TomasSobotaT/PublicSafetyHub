using System.Security.Claims;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Models.Auth.Requests;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IAuthService
{
    Task<ApplicationResult<AuthorizationFlowResult>> PrepareAuthorizationAsync();

    Task<ApplicationResult<AuthorizationFlowResult>> AuthorizeAsync();

    Task<ApplicationResult<ClaimsPrincipal>> LoginAsync(string email, string password, string clientId, IEnumerable<string> scopes);

    Task<ApplicationResult<ClaimsPrincipal>> RefreshAsync(ClaimsPrincipal principal, IEnumerable<string> scopes);

    Task<ApplicationResult<NoValueResult>> LogoutAsync();

    Task<ApplicationResult<NoValueResult>> DeleteUserAsync(DeleteUserRequest deleteUserRequest);
}
