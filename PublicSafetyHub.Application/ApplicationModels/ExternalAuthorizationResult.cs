namespace PublicSafetyHub.Application.ApplicationModels;

public sealed class ExternalAuthorizationResult
{
    public int UserId { get; set; }

    public string SecurityStamp { get; set; }

    public string Provider { get; set; }

    public string ProviderKey { get; set; }
}
