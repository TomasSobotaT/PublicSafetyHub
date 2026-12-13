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

    public async Task<string> GetAccessTokenAsync()
    {
        await sessionLock.WaitAsync();

        try
        {
            return DateTimeOffset.UtcNow < accessTokenExpiresAt
                ? accessToken
                : await RefreshAccessTokenAsync();
        }
        finally
        {
            sessionLock.Release();
        }
    }

    public async Task LogoutAsync()
    {
        await sessionLock.WaitAsync();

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
        }
    }

    public void Dispose()
    {
        sessionLock.Dispose();
    }

    private async Task<string> RefreshAccessTokenAsync()
    {
        using var request = CreateSessionRequest($"{WebAuthPath}refresh");
        request.Content = new FormUrlEncodedContent([]);
        var refreshStartedAt = DateTimeOffset.UtcNow;
        using var response = await httpClient.SendAsync(request);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var error = await response.Content.ReadFromJsonAsync<OAuthErrorResponse>();

            if (error?.Error == "invalid_grant")
            {
                accessToken = null;
                accessTokenExpiresAt = default;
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

    private static HttpRequestMessage CreateSessionRequest(string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.SameOrigin);

        return request;
    }
}
