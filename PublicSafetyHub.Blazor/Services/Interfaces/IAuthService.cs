using PublicSafetyHub.Blazor.Models;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IAuthService
{
    event Action AccessTokenChanged;

    Task<AuthorizationTransactionResponse> PrepareWebAuthorizationAsync();

    Task<WebLoginResult> SubmitWebLoginAsync(string transactionId, string email, string password);

    Task RegisterAsync(RegisterUserRequest request);

    Task ResendEmailConfirmationAsync(string email);

    Task<WebLoginCompletionResult> CompleteWebLoginAsync(string code, string state);

    string GetCachedAccessToken();

    Task<string> GetAccessTokenAsync();

    Task LogoutAsync();
}
