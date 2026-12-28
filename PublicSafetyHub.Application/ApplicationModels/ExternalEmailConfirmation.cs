namespace PublicSafetyHub.Application.ApplicationModels;

internal sealed class ExternalEmailConfirmation
{
    public required byte[] CodeHash { get; init; }

    public required ExternalRegistrationInfo Registration { get; init; }

    public required DateTime ExpiresAt { get; init; }

    public int RemainingAttempts { get; set; }
}
