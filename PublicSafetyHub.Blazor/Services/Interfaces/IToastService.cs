using PublicSafetyHub.Blazor.Models;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IToastService
{
    const int DefaultDurationMilliseconds = 5000;

    event Action Changed;

    ToastMessage Current { get; }

    void ShowError(string message, int durationMilliseconds = DefaultDurationMilliseconds);

    void ShowInfo(string message, int durationMilliseconds = DefaultDurationMilliseconds);

    void ShowSuccess(string message, int durationMilliseconds = DefaultDurationMilliseconds);

    void Dismiss();
}
