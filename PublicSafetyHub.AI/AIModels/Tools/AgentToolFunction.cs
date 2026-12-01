namespace PublicSafetyHub.AI.AIModels.Tools;

public class AgentToolFunction
{
    public string Name { get; init; }

    public string Description { get; init; }

    public Delegate Handler { get; init; }

    public bool RequiresApproval { get; init; }
}
