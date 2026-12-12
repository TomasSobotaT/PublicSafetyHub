namespace PublicSafetyHub.Blazor.Auth;

public static class AuthClientConstants
{
    public const string ClientId = "public-safety-hub";

    public const string Scopes = "openid roles offline_access public-safety-hub-api";

    public const string CallbackPath = "authentication/login-callback";

    public const string AuthorizePath = "connect/authorize";

    public const string TokenPath = "api/v1/auth/token";

    public const string LogoutPath = "api/v1/auth/Logout";

    public const string LoginIntent = "login";

    public const string RegisterIntent = "register";
}
