using PublicSafetyHub.Blazor.Enums;

namespace PublicSafetyHub.Blazor.Models;

public sealed record ToastMessage(ToastKind Kind, string Text);
