using PublicSafetyHub.Blazor.Auth;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IAuthService
{
    event Action SessionChanged;

    Task<string> StartAuthorizationAsync();

    Task<AuthResult> SubmitAsync(string transactionId, string intent, string email, string password, string confirmPassword);

    Task<AuthSession> GetSessionAsync();

    Task<string> GetAccessTokenAsync();

    Task LogoutAsync();
}
