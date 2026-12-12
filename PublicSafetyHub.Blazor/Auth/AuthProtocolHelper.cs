using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PublicSafetyHub.Blazor.Auth;

public static class AuthProtocolHelper
{
    public const string AuthenticationType = "PublicSafetyHub";

    public static string CreateRandomValue() => Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    public static string CreateCodeChallenge(string codeVerifier) =>
        Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier)));

    public static JsonElement ReadJwtPayload(string token)
    {
        var parts = token?.Split('.');

        if (parts is not { Length: 3 })
        {
            throw new FormatException("Token nemá formát JWT.");
        }

        using var document = JsonDocument.Parse(Base64UrlDecode(parts[1]));
        return document.RootElement.Clone();
    }

    public static ClaimsPrincipal CreatePrincipal(string idToken, string email)
    {
        var payload = ReadJwtPayload(idToken);
        var identity = new ClaimsIdentity(AuthenticationType, ClaimTypes.Name, ClaimTypes.Role);

        if (payload.TryGetProperty("sub", out var subject))
        {
            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, subject.ToString()));
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            identity.AddClaim(new Claim(ClaimTypes.Name, email));
            identity.AddClaim(new Claim(ClaimTypes.Email, email));
        }

        if (payload.TryGetProperty("role", out var roles))
        {
            var values = roles.ValueKind == JsonValueKind.Array
                ? roles.EnumerateArray().Select(role => role.GetString())
                : [roles.GetString()];

            foreach (var role in values.Where(role => !string.IsNullOrWhiteSpace(role)).Distinct(StringComparer.Ordinal))
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, role));
            }
        }

        return new ClaimsPrincipal(identity);
    }

    public static string Base64UrlEncode(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '='));
    }
}
