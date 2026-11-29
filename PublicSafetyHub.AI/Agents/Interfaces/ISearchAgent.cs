using Microsoft.Agents.AI;

namespace PublicSafetyHub.AI.Agents.Interfaces;

public interface ISearchAgent
{
    AIAgent CreateAgent();
}
