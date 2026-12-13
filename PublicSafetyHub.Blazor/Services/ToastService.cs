using PublicSafetyHub.Blazor.Enums;
using PublicSafetyHub.Blazor.Models;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Services;

public sealed class ToastService : IToastService, IDisposable
{
    private CancellationTokenSource dismissalCancellation;

    public event Action Changed;

    public ToastMessage Current { get; private set; }

    public void ShowError(string message, int durationMilliseconds = IToastService.DefaultDurationMilliseconds)
    {
        Show(ToastKind.Error, message, durationMilliseconds);
    }

    public void ShowInfo(string message, int durationMilliseconds = IToastService.DefaultDurationMilliseconds)
    {
        Show(ToastKind.Information, message, durationMilliseconds);
    }

    public void ShowSuccess(string message, int durationMilliseconds = IToastService.DefaultDurationMilliseconds)
    {
        Show(ToastKind.Success, message, durationMilliseconds);
    }

    public void Dismiss()
    {
        CancelDismissal();
        Current = null;
        Changed?.Invoke();
    }

    public void Dispose()
    {
        CancelDismissal();
    }

    private void Show(ToastKind kind, string message, int durationMilliseconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(durationMilliseconds);
        CancelDismissal();

        var toast = new ToastMessage(kind, message);
        Current = toast;

        if (durationMilliseconds > 0)
        {
            dismissalCancellation = new CancellationTokenSource();
            _ = DismissAfterAsync(toast, durationMilliseconds, dismissalCancellation.Token);
        }

        Changed?.Invoke();
    }

    private async Task DismissAfterAsync(ToastMessage toast, int durationMilliseconds, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(durationMilliseconds, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        if (ReferenceEquals(Current, toast))
        {
            Dismiss();
        }
    }

    private void CancelDismissal()
    {
        dismissalCancellation?.Cancel();
        dismissalCancellation?.Dispose();
        dismissalCancellation = null;
    }
}
