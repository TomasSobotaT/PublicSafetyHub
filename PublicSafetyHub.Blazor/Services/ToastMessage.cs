namespace PublicSafetyHub.Blazor.Services;

public sealed record ToastMessage(ToastKind Kind, string Text);

public enum ToastKind
{
    Error,
    Information,
    Success
}
