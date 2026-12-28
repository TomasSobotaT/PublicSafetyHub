namespace PublicSafetyHub.Core.Configurations;

public interface IGitHubAuthOptions
{
    string ClientId { get; }

    string ClientSecret { get; }
}
