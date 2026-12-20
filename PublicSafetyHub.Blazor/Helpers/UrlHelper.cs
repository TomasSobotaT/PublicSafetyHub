namespace PublicSafetyHub.Blazor.Helpers;

internal static class UrlHelper
{
    public static bool TryCreateAbsoluteUri(string url, out Uri uri)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            uri = null;
            return false;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out uri);
    }

    public static bool TryCreateHttpUri(string url, out Uri uri)
    {
        if (TryCreateAbsoluteUri(url, out var parsedUri) && (parsedUri.Scheme == Uri.UriSchemeHttp || parsedUri.Scheme == Uri.UriSchemeHttps))
        {
            uri = parsedUri;
            return true;
        }

        uri = null;
        return false;
    }

    public static bool TryCreateHttpsUri(string url, out Uri uri)
    {
        if (TryCreateAbsoluteUri(url, out var parsedUri) && parsedUri.Scheme == Uri.UriSchemeHttps)
        {
            uri = parsedUri;
            return true;
        }

        uri = null;
        return false;
    }

    public static bool IsSameOriginApiUri(Uri uri, Uri baseAddress)
    {
        return uri is { IsAbsoluteUri: true } &&
            Uri.Compare(uri, baseAddress, UriComponents.SchemeAndServer, UriFormat.UriEscaped, StringComparison.OrdinalIgnoreCase) == 0 &&
            uri.AbsolutePath.StartsWith("/api/", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsAbsoluteUrl(string url) => TryCreateAbsoluteUri(url, out _);

    public static bool IsHttpsUrl(string url) => TryCreateHttpsUri(url, out _);

    public static bool IsHttpUrl(string url) => TryCreateHttpUri(url, out _);
}
