namespace PublicSafetyHub.Blazor.Models;

public sealed record WebLoginResult(Uri Callback, string ErrorMessage, string ErrorCode = null);
