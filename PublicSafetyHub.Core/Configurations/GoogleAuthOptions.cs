namespace PublicSafetyHub.Core.Configurations;

public class GoogleAuthOptions : IGoogleAuthOptions
{
    public string ClientId { get; set; }

    public string ClientSecret { get; set; }
}
