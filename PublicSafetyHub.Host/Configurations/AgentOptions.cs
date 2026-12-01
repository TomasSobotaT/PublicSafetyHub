using PublicSafetyHub.AI.Agents.Interfaces;

namespace PublicSafetyHub.Host.Configurations;

public class AgentOptions : IAgentOptions
{
    public string Name { get; set; }

    public string Description { get; set; }

    public string Instructions { get; set; }
}
