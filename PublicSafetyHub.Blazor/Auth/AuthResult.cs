namespace PublicSafetyHub.Blazor.Auth;

public sealed record AuthResult(bool Succeeded, string ErrorMessage = null)
{
    public static AuthResult Success { get; } = new(true);

    public static AuthResult Failure(string errorMessage) => new(false, errorMessage);
}
