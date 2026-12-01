namespace PublicSafetyHub.Core.Configurations;

public interface IAgentOptions
{
    string Name { get; }

    string Description { get; }

    string Instructions { get; }
}
