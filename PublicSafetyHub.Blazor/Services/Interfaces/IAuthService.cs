using PublicSafetyHub.Blazor.Models;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IAuthService
{
    event Action AccessTokenChanged;

    Task<WebLoginResult> SubmitWebLoginAsync(string email, string password);

    Task StartExternalLoginAsync(string provider);

    Task<ExternalRegistrationResponse> GetExternalRegistrationAsync(string flow);

    Task<CompleteExternalRegistrationResponse> CompleteExternalRegistrationAsync(CompleteExternalRegistrationRequest request);

    Task CancelExternalRegistrationAsync(string flow);

    Task ClearPendingWebAuthorizationAsync();

    Task RegisterAsync(RegisterUserRequest request);

    Task ResendEmailConfirmationAsync(string email);

    Task<WebLoginCompletionResult> CompleteWebLoginAsync(string code, string state);

    string GetCachedAccessToken();

    Task<string> GetAccessTokenAsync();

    Task LogoutAsync();
}
