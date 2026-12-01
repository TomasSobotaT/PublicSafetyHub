namespace PublicSafetyHub.Core.Configurations;

public class AgentOptions : IAgentOptions
{
    public string Name { get; set; }

    public string Description { get; set; }

    public string Instructions { get; set; }
}
