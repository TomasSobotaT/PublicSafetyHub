using Microsoft.Agents.AI;
using PublicSafetyHub.AI.Tools.Interfaces;

namespace PublicSafetyHub.AI.Agents.Interfaces;

public interface IInternalAgent
{
    AIAgent CreateAgent(IEnumerable<IAgentTool> tools);
}
