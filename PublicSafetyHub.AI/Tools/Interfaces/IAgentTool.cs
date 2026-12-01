using PublicSafetyHub.AI.AIModels.Tools;

namespace PublicSafetyHub.AI.Tools.Interfaces;

public interface IAgentTool
{
    IReadOnlyList<AgentToolFunction> GetFunctions();
}
