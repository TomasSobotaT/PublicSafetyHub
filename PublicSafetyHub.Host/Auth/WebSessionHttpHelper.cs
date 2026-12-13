namespace PublicSafetyHub.Host.Auth;

internal static class WebSessionHttpHelper
{
    private const string CookieName = "__Secure-PublicSafetyHub-WebSession";
    private const string VersionedCookieName = "__Secure-PublicSafetyHub-WebSession-v1.0";
    private const string SessionPath = "/api/v1/auth/web";
    private const string VersionedSessionPath = "/api/v1.0/auth/web";

    public const string RefreshPath = SessionPath + "/refresh";
    public const string VersionedRefreshPath = VersionedSessionPath + "/refresh";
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
        // Prohlížeč posílá cookie jen pod její cestou. Obě varianty URL přitom patří k jedné relaci.
        response.Cookies.Append(CookieName, sessionId, CreateSessionCookieOptions(SessionPath, expiresAt));
        response.Cookies.Append(VersionedCookieName, sessionId, CreateSessionCookieOptions(VersionedSessionPath, expiresAt));
    }

    public static string GetSessionId(HttpRequest request)
    {
        var cookieName = request.Path.StartsWithSegments(VersionedSessionPath) ? VersionedCookieName : CookieName;
        return request.Cookies[cookieName];
    }

    public static void DeleteSessionCookie(HttpResponse response)
    {
        response.Cookies.Delete(CookieName, CreateSessionCookieOptions(SessionPath));
        response.Cookies.Delete(VersionedCookieName, CreateSessionCookieOptions(VersionedSessionPath));
    }

    private static CookieOptions CreateSessionCookieOptions(string path, DateTimeOffset? expiresAt = null)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = path,
            Expires = expiresAt
        };
    }
}
