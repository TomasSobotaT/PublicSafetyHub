namespace PublicSafetyHub.Core.Configurations;

public class GitHubAuthOptions : IGitHubAuthOptions
{
    public string ClientId { get; set; }

    public string ClientSecret { get; set; }
}
