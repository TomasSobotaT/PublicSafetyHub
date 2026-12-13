using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using PublicSafetyHub.Blazor.Services.Interfaces;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Blazor.Services;

public sealed class AuthService(HttpClient httpClient) : IAuthService, IDisposable
{
    private const string WebAuthPath = "api/v1/auth/web/";
    private readonly SemaphoreSlim sessionLock = new(1, 1);
    private string accessToken;
    private DateTimeOffset accessTokenExpiresAt;
    public event Action AccessTokenChanged;

    public string GetCachedAccessToken()
    {
        return DateTimeOffset.UtcNow < accessTokenExpiresAt ? accessToken : null;
    }

    public async Task<string> GetAccessTokenAsync()
    {
        await sessionLock.WaitAsync();
        var previousAccessToken = accessToken;

        try
        {
            return GetCachedAccessToken() ?? await RefreshAccessTokenAsync();
        }
        finally
        {
            sessionLock.Release();
            NotifyAccessTokenChange(previousAccessToken);
        }
    }

    public async Task LogoutAsync()
    {
        await sessionLock.WaitAsync();
        var previousAccessToken = accessToken;

        try
        {
            using var request = CreateSessionRequest($"{WebAuthPath}logout");
            using var response = await httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            accessToken = null;
            accessTokenExpiresAt = default;
        }
        finally
        {
            sessionLock.Release();
            NotifyAccessTokenChange(previousAccessToken);
        }
    }

    public void Dispose()
    {
        sessionLock.Dispose();
    }

    private async Task<string> RefreshAccessTokenAsync()
    {
        accessToken = null;
        accessTokenExpiresAt = default;

        using var request = CreateSessionRequest($"{WebAuthPath}refresh");
        request.Content = new FormUrlEncodedContent([]);
        var refreshStartedAt = DateTimeOffset.UtcNow;
        using var response = await httpClient.SendAsync(request);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var error = await response.Content.ReadFromJsonAsync<OAuthErrorResponse>();

            if (error?.Error == "invalid_grant")
            {
                return null;
            }
        }

        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>();

        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken) || token.ExpiresIn <= 0)
        {
            throw new JsonException("Odpověď na obnovu relace neobsahuje access token s platnou dobou platnosti.");
        }

        accessTokenExpiresAt = refreshStartedAt.AddSeconds(token.ExpiresIn);
        accessToken = accessTokenExpiresAt > DateTimeOffset.UtcNow ? token.AccessToken : null;

        return accessToken;
    }

    private void NotifyAccessTokenChange(string previousAccessToken)
    {
        if (previousAccessToken != accessToken)
        {
            AccessTokenChanged?.Invoke();
        }
    }

    private static HttpRequestMessage CreateSessionRequest(string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.SameOrigin);

        return request;
    }
}
