using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Auth;

public sealed class AppAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));
    private readonly IAuthService authService;

    public AppAuthenticationStateProvider(IAuthService authService)
    {
        this.authService = authService;
        authService.SessionChanged += OnSessionChanged;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var session = await authService.GetSessionAsync();

        if (session is null)
        {
            return Anonymous;
        }

        try
        {
            return new AuthenticationState(AuthProtocolHelper.CreatePrincipal(session.IdToken, session.Email));
        }
        catch (Exception exception) when (exception is FormatException or JsonException or InvalidOperationException)
        {
            return Anonymous;
        }
    }

    public void Dispose() => authService.SessionChanged -= OnSessionChanged;

    private void OnSessionChanged() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
}
