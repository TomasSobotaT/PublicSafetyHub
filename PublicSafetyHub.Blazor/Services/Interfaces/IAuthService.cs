using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IAuthService
{
    event Action AccessTokenChanged;

    Task<AuthorizationTransactionResponse> PrepareWebAuthorizationAsync();

    string GetCachedAccessToken();

    Task<string> GetAccessTokenAsync();

    Task LogoutAsync();
}
