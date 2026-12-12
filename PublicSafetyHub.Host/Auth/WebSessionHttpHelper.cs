namespace PublicSafetyHub.Host.Auth;

internal static class WebSessionHttpHelper
{
    public const string CookieName = "__Secure-PublicSafetyHub-WebSession";
    public const string RefreshPath = "/api/v1/auth/web/refresh";
    public const string VersionedRefreshPath = "/api/v1.0/auth/web/refresh";
    public const string TokenProtectionPurpose = "PublicSafetyHub.WebSession.RefreshToken";

    public static bool IsRefreshPath(PathString path)
    {
        return path.Value?.TrimEnd('/').ToLowerInvariant() is RefreshPath or VersionedRefreshPath;
    }

    public static bool HasTrustedOrigin(HttpRequest request, string issuer)
    {
        var issuerOrigin = new Uri(issuer).GetLeftPart(UriPartial.Authority);
        var requestOrigin = $"{request.Scheme}://{request.Host}";
        var browserOrigin = request.Headers.Origin;

        return request.IsHttps && requestOrigin == issuerOrigin && browserOrigin.Count == 1 && browserOrigin[0] == issuerOrigin;
    }

    public static void AppendSessionCookie(HttpResponse response, string sessionId, DateTimeOffset expiresAt)
    {
        var options = CreateSessionCookieOptions();
        options.Expires = expiresAt;
        response.Cookies.Append(CookieName, sessionId, options);
    }

    public static void DeleteSessionCookie(HttpResponse response)
    {
        response.Cookies.Delete(CookieName, CreateSessionCookieOptions());
    }

    private static CookieOptions CreateSessionCookieOptions()
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth/web"
        };
    }
}
