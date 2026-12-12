namespace PublicSafetyHub.Blazor.Auth;

public sealed class AuthSession
{
    public string AccessToken { get; set; }

    public string RefreshToken { get; set; }

    public string IdToken { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public string Email { get; set; }
}
