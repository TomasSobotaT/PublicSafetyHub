namespace PublicSafetyHub.Blazor.Models;

public sealed record WebLoginCompletionResult(string ErrorMessage)
{
    public bool IsSuccess => ErrorMessage is null;
}
