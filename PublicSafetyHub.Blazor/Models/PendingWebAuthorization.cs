namespace PublicSafetyHub.Blazor.Models;

internal sealed record PendingWebAuthorization(string State, string CodeVerifier, string RedirectUri);
