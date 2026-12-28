namespace PublicSafetyHub.Core.Configurations;

public interface IMicrosoftAuthOptions
{
    string ClientId { get; }

    string ClientSecret { get; }
}
