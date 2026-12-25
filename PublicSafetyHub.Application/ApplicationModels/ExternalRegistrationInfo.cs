namespace PublicSafetyHub.Application.ApplicationModels;

public sealed class ExternalRegistrationInfo
{
    public string Provider { get; set; }

    public string ProviderKey { get; set; }

    public string Email { get; set; }

    public bool EmailVerified { get; set; }

    public string HostedDomain { get; set; }
}
