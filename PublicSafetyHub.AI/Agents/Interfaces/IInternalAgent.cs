using Microsoft.Agents.AI;

namespace PublicSafetyHub.AI.Agents.Interfaces;

public interface IInternalAgent
{
    AIAgent CreateAgent();
}
