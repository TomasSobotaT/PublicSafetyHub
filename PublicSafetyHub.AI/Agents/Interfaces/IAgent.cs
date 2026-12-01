using Microsoft.Agents.AI;
using PublicSafetyHub.AI.Tools.Interfaces;

namespace PublicSafetyHub.AI.Agents.Interfaces;

public interface IAgent
{
    AIAgent CreateAgent(IEnumerable<IAgentTool> tools, bool allowWebSearch = false);

    IAgentTool CreateAgentAsTool(IEnumerable<IAgentTool> tools, bool allowWebSearch = false);
}
