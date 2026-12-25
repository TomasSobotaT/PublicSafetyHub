using OpenIddict.Abstractions;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.ApplicationModels;

internal sealed class ExternalAuthTransaction
{
    public string TransactionId { get; set; }

    public string Flow { get; set; }

    public AuthTransactionPurpose Purpose { get; set; }

    public string Provider { get; set; }

    public Dictionary<string, OpenIddictParameter> Parameters { get; set; }

    public DateTime ExpiresAt { get; set; }

    public ExternalAuthTransactionPhase Phase { get; set; } = ExternalAuthTransactionPhase.WaitingForProvider;

    public int? UserId { get; set; }

    public string SecurityStamp { get; set; }

    public string ProviderKey { get; set; }

    public string Email { get; set; }

    public bool EmailVerified { get; set; }

    public string HostedDomain { get; set; }
}
