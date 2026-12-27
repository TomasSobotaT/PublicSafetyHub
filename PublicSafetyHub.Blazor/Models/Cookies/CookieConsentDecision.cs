namespace PublicSafetyHub.Blazor.Models.Cookies;

public sealed record CookieConsentDecision(int Version, DateTimeOffset DecidedAt, bool Analytics, bool Diagnostics);
