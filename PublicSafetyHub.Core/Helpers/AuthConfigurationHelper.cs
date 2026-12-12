using PublicSafetyHub.Base.OpenIddictAuth;

namespace PublicSafetyHub.Core.Helpers;

public static class AuthConfigurationHelper
{
    public static void Validate(IAuthOptions authOptions)
    {
        if (!TryGetHttpsIssuerOrigin(authOptions.Issuer, out var issuer))
        {
            throw new InvalidOperationException("AuthOptions:Issuer must be an HTTPS origin without a path, query, fragment or user information.");
        }

        if (!HasUniqueClientIds(authOptions.Clients))
        {
            throw new InvalidOperationException("AuthOptions:Clients must contain unique, nonempty client identifiers.");
        }

        foreach (var client in authOptions.Clients)
        {
            ValidateClient(client, issuer);
        }
    }

    private static void ValidateClient(AuthClientOptions client, Uri issuer)
    {
        var isWebClient = client.ClientId == AuthConstants.WebClientId;

        if (!HasValidRedirectUriList(client))
        {
            throw new InvalidOperationException($"Configure exact, unique redirect URIs for client '{client.ClientId}' before enabling it.");
        }

        foreach (var address in client.RedirectUris)
        {
            if (!TryGetAllowedRedirectUri(address, out var redirectUri))
            {
                throw new InvalidOperationException($"Client '{client.ClientId}' requires exact HTTPS or reverse-domain native callback URIs, without wildcards, fragments or user information.");
            }

            if (isWebClient && !HasSameOrigin(redirectUri, issuer))
            {
                throw new InvalidOperationException("The web OAuth client requires callback URIs on the issuer origin.");
            }
        }

        if (!HasAllowedScopesWithApiAccess(client.Scopes))
        {
            throw new InvalidOperationException($"Client '{client.ClientId}' must include the API scope and may additionally allow openid, roles and offline_access.");
        }

        if (isWebClient && !client.Scopes.Contains("offline_access", StringComparer.Ordinal))
        {
            throw new InvalidOperationException("The web OAuth client requires the offline_access scope for session renewal.");
        }
    }

    private static bool TryGetHttpsIssuerOrigin(string address, out Uri issuer)
    {
        return Uri.TryCreate(address, UriKind.Absolute, out issuer) &&
            issuer.Scheme == Uri.UriSchemeHttps &&
            string.IsNullOrWhiteSpace(issuer.UserInfo) &&
            issuer.AbsolutePath == "/" &&
            string.IsNullOrWhiteSpace(issuer.Query) &&
            string.IsNullOrWhiteSpace(issuer.Fragment);
    }

    private static bool HasUniqueClientIds(AuthClientOptions[] clients)
    {
        return clients is { Length: > 0 } &&
            clients.All(client => client is not null && !string.IsNullOrWhiteSpace(client.ClientId)) &&
            clients.Select(client => client.ClientId).Distinct(StringComparer.Ordinal).Count() == clients.Length;
    }

    private static bool HasValidRedirectUriList(AuthClientOptions client)
    {
        return client.RedirectUris is not null &&
            (!client.Enabled || client.RedirectUris.Length > 0) &&
            client.RedirectUris.Distinct(StringComparer.Ordinal).Count() == client.RedirectUris.Length;
    }

    private static bool TryGetAllowedRedirectUri(string address, out Uri redirectUri)
    {
        return Uri.TryCreate(address, UriKind.Absolute, out redirectUri) &&
            !Uri.UnescapeDataString(address).Contains('*') &&
            string.IsNullOrWhiteSpace(redirectUri.Fragment) &&
            string.IsNullOrWhiteSpace(redirectUri.UserInfo) &&
            (redirectUri.Scheme == Uri.UriSchemeHttps || redirectUri.Scheme.Contains('.'));
    }

    private static bool HasSameOrigin(Uri redirectUri, Uri issuer)
    {
        return string.Equals(redirectUri.GetLeftPart(UriPartial.Authority), issuer.GetLeftPart(UriPartial.Authority), StringComparison.Ordinal);
    }

    private static bool HasAllowedScopesWithApiAccess(string[] scopes)
    {
        return scopes is not null &&
            scopes.Contains(AuthConstants.ApiScope, StringComparer.Ordinal) &&
            scopes.All(scope => scope is "openid" or "roles" or "offline_access" or AuthConstants.ApiScope);
    }
}
