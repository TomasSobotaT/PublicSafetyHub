namespace PublicSafetyHub.Core.Helpers;

public static class UrlHelper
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

    public static bool TryCreateUri(Uri baseUri, string relativeOrAbsoluteUrl, out Uri uri)
    {
        if (baseUri is null || string.IsNullOrWhiteSpace(relativeOrAbsoluteUrl))
        {
            uri = null;
            return false;
        }

        return Uri.TryCreate(baseUri, relativeOrAbsoluteUrl, out uri);
    }

    public static bool TryCreateHttpUri(string url, out Uri uri)
    {
        if (TryCreateAbsoluteUri(url, out var parsedUri)
            && (parsedUri.Scheme == Uri.UriSchemeHttp || parsedUri.Scheme == Uri.UriSchemeHttps))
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


    public static bool TryCreateHttpsOriginUri(string url, out Uri uri)
    {
        if (TryCreateHttpsUri(url, out var parsedUri)
            && string.IsNullOrWhiteSpace(parsedUri.UserInfo)
            && parsedUri.AbsolutePath == "/"
            && string.IsNullOrWhiteSpace(parsedUri.Query)
            && string.IsNullOrWhiteSpace(parsedUri.Fragment))
        {
            uri = parsedUri;
            return true;
        }

        uri = null;
        return false;
    }

    public static string RemoveFragment(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        return new UriBuilder(uri) { Fragment = string.Empty }.Uri.AbsoluteUri;
    }

    public static bool IsAbsoluteUrl(string url) => TryCreateAbsoluteUri(url, out _);

    public static bool IsHttpsUrl(string url) => TryCreateHttpsUri(url, out _);

    public static bool IsHttpUrl(string url) => TryCreateHttpUri(url, out _);
}
