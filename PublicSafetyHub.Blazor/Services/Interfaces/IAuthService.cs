using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IAuthService
{
    event Action AccessTokenChanged;

    Task<AuthorizationTransactionResponse> PrepareWebAuthorizationAsync();

    Task<Uri> SubmitWebLoginAsync(string transactionId, string email, string password);

    string GetCachedAccessToken();

    Task<string> GetAccessTokenAsync();

    Task LogoutAsync();
}
