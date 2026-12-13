namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IAuthService
{
    Task<string> GetAccessTokenAsync();

    Task LogoutAsync();
}
