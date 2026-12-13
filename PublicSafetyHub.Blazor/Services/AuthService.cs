using System.Buffers.Text;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Blazor.Models;
using PublicSafetyHub.Blazor.Services.Interfaces;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Blazor.Services;

public sealed class AuthService(HttpClient httpClient, IJSRuntime jsRuntime) : IAuthService, IDisposable
{
    private const string AuthorizationPath = "connect/authorize";
    private const string WebClientId = "public-safety-hub-web";
    private const string WebScopes = "roles offline_access public-safety-hub-api";
    private const string WebCallbackPath = "authentication/login-callback";
    private const string PendingAuthorizationStorageKey = "PublicSafetyHub.PendingWebAuthorization";
    private const string WebAuthPath = "api/v1/auth/web/";
    private readonly SemaphoreSlim sessionLock = new(1, 1);
    private string accessToken;
    private DateTimeOffset accessTokenExpiresAt;
    public event Action AccessTokenChanged;

    public async Task<AuthorizationTransactionResponse> PrepareWebAuthorizationAsync()
    {
        var state = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var codeVerifier = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var codeChallenge = CreateCodeChallenge(codeVerifier);
        var redirectUri = new Uri(httpClient.BaseAddress, WebCallbackPath).AbsoluteUri;

        var authorizationParameters = new Dictionary<string, string>
        {
            ["client_id"] = WebClientId,
            ["redirect_uri"] = redirectUri,
            ["response_type"] = "code",
            ["scope"] = WebScopes,
            ["state"] = state,
            ["code_challenge"] = codeChallenge,
            ["code_challenge_method"] = "S256"
        };

        using var encodedParameters = new FormUrlEncodedContent(authorizationParameters);
        var query = await encodedParameters.ReadAsStringAsync();
        var authorizationUrl = $"{AuthorizationPath}?{query}";
        using var response = await httpClient.GetAsync(authorizationUrl);
        await response.EnsureApiSuccessAsync();

        var transaction = await response.Content.ReadFromJsonAsync<AuthorizationTransactionResponse>();

        if (string.IsNullOrWhiteSpace(transaction?.TransactionId))
        {
            throw new JsonException("Odpověď na zahájení přihlášení neobsahuje ID autorizační transakce.");
        }

        var pendingAuthorization = new JsonObject
        {
            ["state"] = state,
            ["codeVerifier"] = codeVerifier,
            ["redirectUri"] = redirectUri
        };

        var pendingAuthorizationJson = pendingAuthorization.ToJsonString();
        await jsRuntime.InvokeVoidAsync("sessionStorage.setItem", PendingAuthorizationStorageKey, pendingAuthorizationJson);

        return transaction;
    }

    public async Task<WebLoginResult> SubmitWebLoginAsync(string transactionId, string email, string password)
    {
        var loginParameters = new Dictionary<string, string>
        {
            ["transaction_id"] = transactionId,
            ["intent"] = "login",
            ["email"] = email,
            ["password"] = password
        };

        using var formContent = new FormUrlEncodedContent(loginParameters);
        var body = await formContent.ReadAsStringAsync();

        var requestOptions = new
        {
            method = "POST",
            headers = new Dictionary<string, string> { ["Content-Type"] = "application/x-www-form-urlencoded" },
            body,
            mode = "same-origin",
            credentials = "same-origin",
            cache = "no-store"
        };

        var authorizationUri = new Uri(httpClient.BaseAddress, AuthorizationPath);
        await using var response = await jsRuntime.InvokeAsync<IJSObjectReference>("fetch", authorizationUri.AbsoluteUri, requestOptions);
        var status = (HttpStatusCode)await jsRuntime.InvokeAsync<int>("Reflect.get", response, "status");

        if ((int)status >= 400)
        {
            var errorBody = await response.InvokeAsync<string>("text");
            var message = ApiErrorHelper.GetMessage(errorBody);
            return new WebLoginResult(Callback: null, ErrorMessage: message);
        }

        var responseUrl = await jsRuntime.InvokeAsync<string>("Reflect.get", response, "url");

        if (TryGetWebLoginCallback(responseUrl, out var callback))
        {
            return new WebLoginResult(Callback: callback, ErrorMessage: null);
        }

        throw new HttpRequestException("Host nevrátil očekávanou návratovou adresu přihlášení.");
    }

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
            await response.EnsureApiSuccessAsync();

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

    private bool TryGetWebLoginCallback(string responseUrl, out Uri callback)
    {
        var expectedCallback = new Uri(httpClient.BaseAddress, WebCallbackPath).AbsoluteUri;
        return Uri.TryCreate(responseUrl, UriKind.Absolute, out callback) && callback.GetLeftPart(UriPartial.Path) == expectedCallback;
    }

    private static string CreateCodeChallenge(string codeVerifier)
    {
        var verifierBytes = Encoding.ASCII.GetBytes(codeVerifier);
        var verifierHash = SHA256.HashData(verifierBytes);
        return Base64Url.EncodeToString(verifierHash);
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

        await response.EnsureApiSuccessAsync();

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
