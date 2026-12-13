namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IAuthService
{
    event Action AccessTokenChanged;

    string GetCachedAccessToken();

    Task<string> GetAccessTokenAsync();

    Task LogoutAsync();
}
