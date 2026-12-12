using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PublicSafetyHub.Blazor.Auth;
using PublicSafetyHub.Blazor.Services.Interfaces;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Blazor.Services;

public sealed class AuthService(IJSRuntime jsRuntime, NavigationManager navigationManager, ILogger<AuthService> logger) : IAuthService, IDisposable
{
    private const string StorageKey = "publicSafetyHub.authSession";
    private static readonly TimeSpan ExpirationTolerance = TimeSpan.FromSeconds(30);

    private readonly HttpClient httpClient = new() { BaseAddress = new Uri(navigationManager.BaseUri) };
    private readonly SemaphoreSlim refreshLock = new(1, 1);
    private PendingAuthorization pendingAuthorization;
    private AuthSession session;
    private bool sessionLoaded;

    public event Action SessionChanged;

    private string RedirectUri => navigationManager.BaseUri + AuthClientConstants.CallbackPath;

    public async Task<string> StartAuthorizationAsync()
    {
        var authorization = new PendingAuthorization(AuthProtocolHelper.CreateRandomValue(), AuthProtocolHelper.CreateRandomValue(),
            AuthProtocolHelper.CreateRandomValue());

        var query = string.Join('&', new Dictionary<string, string>
        {
            ["client_id"] = AuthClientConstants.ClientId,
            ["redirect_uri"] = RedirectUri,
            ["response_type"] = "code",
            ["scope"] = AuthClientConstants.Scopes,
            ["state"] = authorization.State,
            ["nonce"] = authorization.Nonce,
            ["code_challenge"] = AuthProtocolHelper.CreateCodeChallenge(authorization.CodeVerifier),
            ["code_challenge_method"] = "S256"
        }.Select(parameter => $"{parameter.Key}={Uri.EscapeDataString(parameter.Value)}"));

        var response = await httpClient.GetFromJsonAsync<AuthorizationTransactionResponse>($"{AuthClientConstants.AuthorizePath}?{query}");

        if (string.IsNullOrWhiteSpace(response?.TransactionId))
        {
            throw new JsonException("Odpověď serveru neobsahuje autorizační transakci.");
        }

        pendingAuthorization = authorization;
        return response.TransactionId;
    }

    public async Task<AuthResult> SubmitAsync(string transactionId, string intent, string email, string password, string confirmPassword)
    {
        var authorization = pendingAuthorization;
        pendingAuthorization = null;

        if (authorization is null || string.IsNullOrWhiteSpace(transactionId))
        {
            return AuthResult.Failure("Platnost přihlašovacího formuláře vypršela. Zkuste to prosím znovu.");
        }

        var fields = new Dictionary<string, string>
        {
            ["transaction_id"] = transactionId,
            ["intent"] = intent,
            ["email"] = email ?? string.Empty,
            ["password"] = password ?? string.Empty
        };

        if (intent == AuthClientConstants.RegisterIntent)
        {
            fields["confirm_password"] = confirmPassword ?? string.Empty;
        }

        var response = await jsRuntime.InvokeAsync<AuthorizationSubmitResponse>("publicSafetyHubAuth.submitAuthorization",
            navigationManager.BaseUri + AuthClientConstants.AuthorizePath, fields);

        if (!response.Redirected)
        {
            return AuthResult.Failure(ReadProblemMessage(response.Body));
        }

        if (!response.Url.StartsWith(RedirectUri + "?", StringComparison.Ordinal))
        {
            return AuthResult.Failure("Server vrátil neočekávanou odpověď.");
        }

        var callback = HttpUtility.ParseQueryString(new Uri(response.Url).Query);

        if (callback["state"] != authorization.State)
        {
            return AuthResult.Failure("Odpověď serveru neodpovídá přihlašovacímu požadavku.");
        }

        if (!string.IsNullOrEmpty(callback["error"]) || string.IsNullOrEmpty(callback["code"]))
        {
            return AuthResult.Failure(callback["error_description"] ?? "Přihlášení se nezdařilo.");
        }

        var tokens = await RequestTokensAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = AuthClientConstants.ClientId,
            ["code"] = callback["code"],
            ["redirect_uri"] = RedirectUri,
            ["code_verifier"] = authorization.CodeVerifier
        });

        if (tokens is null || string.IsNullOrEmpty(tokens.IdToken) ||
            !AuthProtocolHelper.ReadJwtPayload(tokens.IdToken).TryGetProperty("nonce", out var nonce) || nonce.GetString() != authorization.Nonce)
        {
            return AuthResult.Failure("Nepodařilo se získat přístupové tokeny.");
        }

        await SaveSessionAsync(CreateSession(tokens, email?.Trim()));
        return AuthResult.Success;
    }

    public async Task<AuthSession> GetSessionAsync()
    {
        if (!sessionLoaded)
        {
            var json = await jsRuntime.InvokeAsync<string>("localStorage.getItem", StorageKey);

            try
            {
                session = string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<AuthSession>(json);
            }
            catch (JsonException)
            {
                session = null;
            }

            sessionLoaded = true;
        }

        return session;
    }

    public async Task<string> GetAccessTokenAsync()
    {
        var current = await GetSessionAsync();

        if (current is null || current.ExpiresAt - ExpirationTolerance > DateTimeOffset.UtcNow)
        {
            return current?.AccessToken;
        }

        await refreshLock.WaitAsync();

        try
        {
            current = session;

            if (current is null || current.ExpiresAt - ExpirationTolerance > DateTimeOffset.UtcNow)
            {
                return current?.AccessToken;
            }

            var tokens = string.IsNullOrEmpty(current.RefreshToken) ? null : await RequestTokensAsync(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = AuthClientConstants.ClientId,
                ["refresh_token"] = current.RefreshToken
            });

            if (tokens is null)
            {
                await SaveSessionAsync(null);
                return null;
            }

            var refreshed = CreateSession(tokens, current.Email);
            refreshed.RefreshToken ??= current.RefreshToken;
            refreshed.IdToken ??= current.IdToken;
            await SaveSessionAsync(refreshed);
            return refreshed.AccessToken;
        }
        finally
        {
            refreshLock.Release();
        }
    }

    public async Task LogoutAsync()
    {
        var accessToken = await GetAccessTokenAsync();

        if (accessToken is not null)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, AuthClientConstants.LogoutPath);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                using var response = await httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("Odhlášení na serveru vrátilo stav {StatusCode}.", (int)response.StatusCode);
                }
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning(exception, "Odhlášení na serveru se nezdařilo.");
            }
        }

        await SaveSessionAsync(null);
    }

    public void Dispose()
    {
        httpClient.Dispose();
        refreshLock.Dispose();
    }

    private async Task<TokenResponse> RequestTokensAsync(Dictionary<string, string> fields)
    {
        try
        {
            using var content = new FormUrlEncodedContent(fields);
            using var response = await httpClient.PostAsync(AuthClientConstants.TokenPath, content);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Token endpoint vrátil stav {StatusCode}.", (int)response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<TokenResponse>();
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            logger.LogWarning(exception, "Získání tokenů se nezdařilo.");
            return null;
        }
    }

    private async Task SaveSessionAsync(AuthSession newSession)
    {
        session = newSession;
        sessionLoaded = true;

        if (newSession is null)
        {
            await jsRuntime.InvokeVoidAsync("localStorage.removeItem", StorageKey);
        }
        else
        {
            await jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(newSession));
        }

        SessionChanged?.Invoke();
    }

    private static AuthSession CreateSession(TokenResponse tokens, string email) => new()
    {
        AccessToken = tokens.AccessToken,
        RefreshToken = tokens.RefreshToken,
        IdToken = tokens.IdToken,
        ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(tokens.ExpiresIn),
        Email = email
    };

    private static string ReadProblemMessage(string body)
    {
        const string fallback = "Přihlášení se nezdařilo. Zkuste to prosím znovu.";

        if (string.IsNullOrWhiteSpace(body))
        {
            return fallback;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(error => error.Value.ValueKind == JsonValueKind.Array ? error.Value.EnumerateArray().Select(item => item.GetString()) : [])
                    .Where(message => !string.IsNullOrWhiteSpace(message))
                    .ToList();

                if (messages.Count > 0)
                {
                    return string.Join(" ", messages);
                }
            }

            foreach (var property in new[] { "detail", "title", "error_description" })
            {
                if (root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
                {
                    return value.GetString();
                }
            }
        }
        catch (JsonException)
        {
        }

        return fallback;
    }

    private sealed record PendingAuthorization(string CodeVerifier, string State, string Nonce);

    private sealed class AuthorizationSubmitResponse
    {
        public int Status { get; set; }

        public bool Redirected { get; set; }

        public string Url { get; set; }

        public string Body { get; set; }
    }
}
