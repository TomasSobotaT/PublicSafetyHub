namespace PublicSafetyHub.Blazor.Models;

public sealed record WebLoginCompletionResult(string ErrorMessage, string FailureReason = null)
{
    public bool IsSuccess => ErrorMessage is null;
}
