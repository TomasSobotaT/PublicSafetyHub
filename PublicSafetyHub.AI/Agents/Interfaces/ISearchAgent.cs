using Microsoft.Agents.AI;
using PublicSafetyHub.AI.Tools.Interfaces;

namespace PublicSafetyHub.AI.Agents.Interfaces;

public interface ISearchAgent
{
    AIAgent CreateAgent(IEnumerable<IAgentTool> tools, bool allowWebSearch);
}
