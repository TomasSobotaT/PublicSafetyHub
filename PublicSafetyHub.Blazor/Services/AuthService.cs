using System.Buffers.Text;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Client.Auth;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Models.Web;
using PublicSafetyHub.Blazor.Models;
using PublicSafetyHub.Blazor.Services.Interfaces;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Blazor.Services;

public sealed class AuthService(HttpClient httpClient, IJSRuntime jsRuntime, ILanguageService languageService, IStringLocalizer<AuthMessages> Localizer) : IAuthService, IDisposable
{
    private const string AuthorizationPath = "connect/authorize";
    private const string ExternalLoginStartPath = "api/v1/auth/external/start";
    private const string ExternalRegistrationPath = "api/v1/auth/external/registration";
    private const string ExternalRequestEmailConfirmationPath = "api/v1/auth/external/request-email-confirmation";
    private const string ExternalConfirmEmailPath = "api/v1/auth/external/confirm-email";
    private const string ExternalRegisterPath = "api/v1/auth/external/register";
    private const string ExternalCancelPath = "api/v1/auth/external/cancel";
    private const string WebClientId = "public-safety-hub-web";
    private const string WebScopes = "roles offline_access public-safety-hub-api";
    private const string PendingAuthorizationStorageKey = "PublicSafetyHub.PendingWebAuthorization";
    private const string TokenPath = "api/v1/auth/token";
    private const string ResendConfirmationPath = "api/v1/auth/resend-confirmation";
    private const string WebAuthPath = "api/v1/auth/web/";
    private readonly SemaphoreSlim sessionLock = new(1, 1);
    private string accessToken;
    private DateTimeOffset accessTokenExpiresAt;
    private bool? hasActiveSession;
    public event Action AccessTokenChanged;

    public async Task<WebLoginResult> SubmitWebLoginAsync(string email, string password)
    {
        var transaction = await PrepareWebAuthorizationAsync(storePendingLogin: true);

        var loginParameters = new Dictionary<string, string>
        {
            ["transaction_id"] = transaction.TransactionId,
            ["intent"] = "login",
            ["email"] = email,
            ["password"] = password
        };

        using var formContent = new FormUrlEncodedContent(loginParameters);
        var body = await formContent.ReadAsStringAsync();

        var requestOptions = new
        {
            method = "POST",
            headers = new Dictionary<string, string>
            {
                ["Content-Type"] = "application/x-www-form-urlencoded",
                ["Accept-Language"] = languageService.Language
            },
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
            var message = ApiErrorHelper.GetMessage(errorBody, Localizer["Request_Failed"]);
            var errorCode = ApiErrorHelper.GetCode(errorBody);
            return new WebLoginResult(Callback: null, ErrorMessage: message, ErrorCode: errorCode);
        }

        var responseUrl = await jsRuntime.InvokeAsync<string>("Reflect.get", response, "url");

        if (TryGetWebLoginCallback(responseUrl, out var callback))
        {
            return new WebLoginResult(Callback: callback, ErrorMessage: null);
        }

        throw new HttpRequestException(Localizer["Login_CallbackMissing"].Value);
    }

    public async Task StartExternalLoginAsync(string provider)
    {
        var transaction = await PrepareWebAuthorizationAsync(storePendingLogin: true);
        var startUri = new Uri(httpClient.BaseAddress, ExternalLoginStartPath);

        var fields = new Dictionary<string, string>
        {
            ["transaction_id"] = transaction.TransactionId,
            ["provider"] = provider
        };

        try
        {
            await jsRuntime.InvokeVoidAsync("publicSafetyHubAuth.submitPostForm", startUri.AbsoluteUri, fields);
        }
        catch (JSException)
        {
            await ClearPendingWebAuthorizationAsync();
            throw;
        }
    }

    public async Task<ExternalRegistrationResponse> GetExternalRegistrationAsync(string flow)
    {
        var url = $"{ExternalRegistrationPath}?flow={Uri.EscapeDataString(flow)}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.SameOrigin);
        using var response = await httpClient.SendAsync(request);
        await response.EnsureApiSuccessAsync(Localizer["Request_Failed"]);

        return await response.Content.ReadFromJsonAsync<ExternalRegistrationResponse>();
    }

    public async Task<RequestExternalEmailConfirmationResponse> RequestExternalEmailConfirmationAsync(CompleteExternalRegistrationRequest request)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, ExternalRequestEmailConfirmationPath)
        {
            Content = JsonContent.Create(request)
        };

        httpRequest.SetBrowserRequestCredentials(BrowserRequestCredentials.SameOrigin);
        using var response = await httpClient.SendAsync(httpRequest);
        await response.EnsureApiSuccessAsync(Localizer["Request_Failed"]);

        return await response.Content.ReadFromJsonAsync<RequestExternalEmailConfirmationResponse>();
    }

    public async Task ConfirmExternalEmailAsync(ConfirmExternalEmailRequest request)
    {
        using var response = await httpClient.PostAsJsonAsync(ExternalConfirmEmailPath, request);
        await response.EnsureApiSuccessAsync(Localizer["Request_Failed"]);
    }

    public async Task<CompleteExternalRegistrationResponse> CompleteExternalRegistrationAsync(CompleteExternalRegistrationRequest request)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, ExternalRegisterPath)
        {
            Content = JsonContent.Create(request)
        };

        httpRequest.SetBrowserRequestCredentials(BrowserRequestCredentials.SameOrigin);
        using var response = await httpClient.SendAsync(httpRequest);
        await response.EnsureApiSuccessAsync(Localizer["Request_Failed"]);

        return await response.Content.ReadFromJsonAsync<CompleteExternalRegistrationResponse>();
    }

    public async Task CancelExternalRegistrationAsync(string flow)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, ExternalCancelPath)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["flow"] = flow })
        };

        request.SetBrowserRequestCredentials(BrowserRequestCredentials.SameOrigin);
        using var response = await httpClient.SendAsync(request);

        if (response.StatusCode != HttpStatusCode.BadRequest)
        {
            await response.EnsureApiSuccessAsync(Localizer["Request_Failed"]);
        }

        await ClearPendingWebAuthorizationAsync();
    }

    public async Task ClearPendingWebAuthorizationAsync()
    {
        await jsRuntime.InvokeVoidAsync("sessionStorage.removeItem", PendingAuthorizationStorageKey);
    }

    public async Task RegisterAsync(RegisterUserRequest request)
    {
        var transaction = await PrepareWebAuthorizationAsync(storePendingLogin: false);

        var fields = new Dictionary<string, string>
        {
            ["transaction_id"] = transaction.TransactionId,
            ["intent"] = "register",
            ["email"] = request.Email,
            ["password"] = request.Password,
            ["confirm_password"] = request.ConfirmPassword
        };

        using var form = new FormUrlEncodedContent(fields);
        using var submission = new HttpRequestMessage(HttpMethod.Post, AuthorizationPath) { Content = form };
        submission.SetBrowserRequestOption("redirect", "error");
        using var response = await httpClient.SendAsync(submission);

        await response.EnsureApiSuccessAsync(Localizer["Request_Failed"]);
    }

    public async Task ResendEmailConfirmationAsync(string email)
    {
        var request = new ResendEmailConfirmationRequest { Email = email.Trim() };
        using var response = await httpClient.PostAsJsonAsync(ResendConfirmationPath, request);
        await response.EnsureApiSuccessAsync(Localizer["Request_Failed"]);
    }

    public async Task<WebLoginCompletionResult> CompleteWebLoginAsync(string code, string state)
    {
        await sessionLock.WaitAsync();
        var previousAccessToken = accessToken;

        try
        {
            var pendingAuthorization = await ReadPendingAuthorizationAsync();

            if (!IsMatchingAuthorization(pendingAuthorization, state))
            {
                var reason = pendingAuthorization is null ? "pending_missing" : "authorization_mismatch";
                return new WebLoginCompletionResult(Localizer["Login_AttemptExpired"].Value, reason);
            }

            await jsRuntime.InvokeVoidAsync("sessionStorage.removeItem", PendingAuthorizationStorageKey);

            if (string.IsNullOrWhiteSpace(code))
            {
                return new WebLoginCompletionResult(Localizer["Login_NotCompleted"].Value, "code_missing");
            }

            var tokenParameters = new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = WebClientId,
                ["code"] = code,
                ["code_verifier"] = pendingAuthorization.CodeVerifier,
                ["redirect_uri"] = pendingAuthorization.RedirectUri
            };

            using var request = CreateSessionRequest(TokenPath);
            request.Content = new FormUrlEncodedContent(tokenParameters);
            var requestStartedAt = DateTimeOffset.UtcNow;
            using var response = await httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                return new WebLoginCompletionResult(ApiErrorHelper.GetMessage(errorBody, Localizer["Request_Failed"]),
                    $"token_http_{(int)response.StatusCode}");
            }

            var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
            var storedToken = StoreAccessToken(token, requestStartedAt);

            return storedToken is null
                ? new WebLoginCompletionResult(Localizer["Login_SessionExpired"].Value, "token_invalid")
                : new WebLoginCompletionResult(null);
        }
        finally
        {
            sessionLock.Release();
            NotifyAccessTokenChange(previousAccessToken);
        }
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
            if (hasActiveSession == false)
            {
                return null;
            }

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
            await response.EnsureApiSuccessAsync(Localizer["Request_Failed"]);

            accessToken = null;
            accessTokenExpiresAt = default;
            hasActiveSession = false;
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

    private async Task<AuthorizationTransactionResponse> PrepareWebAuthorizationAsync(bool storePendingLogin)
    {
        var state = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var codeVerifier = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var codeChallenge = CreateCodeChallenge(codeVerifier);
        var redirectUri = GetWebCallbackUri();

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

        await response.EnsureApiSuccessAsync(Localizer["Request_Failed"]);

        var transaction = await response.Content.ReadFromJsonAsync<AuthorizationTransactionResponse>();

        if (string.IsNullOrWhiteSpace(transaction?.TransactionId))
        {
            throw new JsonException(Localizer["Login_TransactionMissing"].Value);
        }

        if (storePendingLogin)
        {
            var pendingAuthorization = new PendingWebAuthorization(state, codeVerifier, redirectUri);
            await StorePendingAuthorizationAsync(pendingAuthorization);
        }

        return transaction;
    }

    private async Task StorePendingAuthorizationAsync(PendingWebAuthorization pendingAuthorization)
    {
        var pendingAuthorizationJson = JsonSerializer.Serialize(pendingAuthorization, JsonSerializerOptions.Web);

        await sessionLock.WaitAsync();
        try
        {
            await jsRuntime.InvokeVoidAsync("sessionStorage.setItem", PendingAuthorizationStorageKey, pendingAuthorizationJson);
        }
        finally
        {
            sessionLock.Release();
        }
    }

    private async Task<PendingWebAuthorization> ReadPendingAuthorizationAsync()
    {
        var pendingAuthorizationJson = await jsRuntime.InvokeAsync<string>("sessionStorage.getItem", PendingAuthorizationStorageKey);

        return string.IsNullOrWhiteSpace(pendingAuthorizationJson)
            ? null
            : JsonSerializer.Deserialize<PendingWebAuthorization>(pendingAuthorizationJson, JsonSerializerOptions.Web);
    }

    private bool IsMatchingAuthorization(PendingWebAuthorization pendingAuthorization, string state)
    {
        var expectedCallback = GetWebCallbackUri();

        return pendingAuthorization is not null &&
            !string.IsNullOrWhiteSpace(state) &&
            string.Equals(pendingAuthorization.State, state, StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(pendingAuthorization.CodeVerifier) &&
            pendingAuthorization.RedirectUri == expectedCallback;
    }

    private bool TryGetWebLoginCallback(string responseUrl, out Uri callback)
    {
        var expectedCallback = GetWebCallbackUri();
        return UrlHelper.TryCreateHttpUri(responseUrl, out callback) && callback.GetLeftPart(UriPartial.Path) == expectedCallback;
    }

    private string GetWebCallbackUri()
    {
        return new Uri(httpClient.BaseAddress, AccountUrl.LoginCallback).AbsoluteUri;
    }

    private async Task<string> RefreshAccessTokenAsync()
    {
        accessToken = null;
        accessTokenExpiresAt = default;

        using var request = CreateSessionRequest($"{WebAuthPath}refresh");
        request.Content = new FormUrlEncodedContent([]);
        var refreshStartedAt = DateTimeOffset.UtcNow;
        using var response = await httpClient.SendAsync(request);

        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            hasActiveSession = false;
            return null;
        }

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var error = await response.Content.ReadFromJsonAsync<OAuthErrorResponse>();

            if (error?.Error == "invalid_grant")
            {
                hasActiveSession = false;
                return null;
            }
        }

        await response.EnsureApiSuccessAsync(Localizer["Request_Failed"]);

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
        return StoreAccessToken(token, refreshStartedAt);
    }

    private string StoreAccessToken(TokenResponse token, DateTimeOffset requestStartedAt)
    {
        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken) || token.ExpiresIn <= 0)
        {
            throw new JsonException(Localizer["Login_TokenMissing"].Value);
        }

        accessTokenExpiresAt = requestStartedAt.AddSeconds(token.ExpiresIn);
        accessToken = accessTokenExpiresAt > DateTimeOffset.UtcNow ? token.AccessToken : null;
        hasActiveSession = accessToken is not null;

        return accessToken;
    }

    private void NotifyAccessTokenChange(string previousAccessToken)
    {
        if (previousAccessToken != accessToken)
        {
            AccessTokenChanged?.Invoke();
        }
    }

    private static string CreateCodeChallenge(string codeVerifier)
    {
        var verifierBytes = Encoding.ASCII.GetBytes(codeVerifier);
        var verifierHash = SHA256.HashData(verifierBytes);
        return Base64Url.EncodeToString(verifierHash);
    }

    private static HttpRequestMessage CreateSessionRequest(string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.SameOrigin);
        return request;
    }
}
