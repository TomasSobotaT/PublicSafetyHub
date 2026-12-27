using System.Buffers.Text;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Services;

public sealed class WebAuthenticationStateService : AuthenticationStateProvider, IDisposable
{
    private const string RoleClaimType = "role";
    private readonly IAuthService authService;
    private readonly ILogger<WebAuthenticationStateService> logger;

    public WebAuthenticationStateService(IAuthService authService, ILogger<WebAuthenticationStateService> logger)
    {
        this.authService = authService;
        this.logger = logger;
        authService.AccessTokenChanged += OnAccessTokenChanged;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var accessToken = authService.GetCachedAccessToken();
        var identity = ReadIdentity(accessToken);
        var user = new ClaimsPrincipal(identity);
        var authenticationState = new AuthenticationState(user);

        return Task.FromResult(authenticationState);
    }

    public void Dispose()
    {
        authService.AccessTokenChanged -= OnAccessTokenChanged;
    }

    private void OnAccessTokenChanged()
    {
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private ClaimsIdentity ReadIdentity(string accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return new ClaimsIdentity();
        }

        var tokenParts = accessToken.Split('.');

        if (tokenParts.Length != 3)
        {
            return new ClaimsIdentity();
        }

        try
        {
            using var payload = JsonDocument.Parse(Base64Url.DecodeFromChars(tokenParts[1]));

            if (payload.RootElement.ValueKind != JsonValueKind.Object)
            {
                return new ClaimsIdentity();
            }

            var identity = new ClaimsIdentity("Bearer", ClaimTypes.Name, RoleClaimType);

            AddStringClaim(identity, payload.RootElement, "sub", ClaimTypes.NameIdentifier);
            AddStringClaim(identity, payload.RootElement, "name", ClaimTypes.Name);
            AddStringClaim(identity, payload.RootElement, "email", ClaimTypes.Email);
            AddRoleClaims(identity, payload.RootElement);

            return identity;
        }
        catch (Exception exception) when (exception is FormatException or JsonException)
        {
            logger.LogError(exception, "Parsing access token payload failed.");
            return new ClaimsIdentity();
        }
    }

    private static void AddStringClaim(ClaimsIdentity identity, JsonElement payload, string propertyName, string claimType)
    {
        if (payload.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String)
        {
            identity.AddClaim(new Claim(claimType, property.GetString()));
        }
    }

    private static void AddRoleClaims(ClaimsIdentity identity, JsonElement payload)
    {
        if (!payload.TryGetProperty(RoleClaimType, out var roles))
        {
            return;
        }

        if (roles.ValueKind == JsonValueKind.String)
        {
            identity.AddClaim(new Claim(RoleClaimType, roles.GetString()));
        }
        else if (roles.ValueKind == JsonValueKind.Array)
        {
            foreach (var role in roles.EnumerateArray())
            {
                if (role.ValueKind == JsonValueKind.String)
                {
                    identity.AddClaim(new Claim(RoleClaimType, role.GetString()));
                }
            }
        }
    }
}
