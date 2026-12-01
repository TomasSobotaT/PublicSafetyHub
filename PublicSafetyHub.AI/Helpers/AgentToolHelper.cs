using Microsoft.Extensions.AI;
using PublicSafetyHub.AI.Tools.Interfaces;

namespace PublicSafetyHub.AI.Helpers;

internal static class AgentToolHelper
{
    public static List<AITool> CreateTools(IEnumerable<IAgentTool> tools, bool allowWebSearch = false)
    {
        ArgumentNullException.ThrowIfNull(tools);

        var agentTools = new List<AITool>();

        foreach (var tool in tools)
        {
            foreach (var definition in tool.GetFunctions())
            {
                var function = AIFunctionFactory.Create(
                    definition.Handler,
                    name: definition.Name,
                    description: definition.Description);

                if (definition.RequiresApproval)
                {
                    function = new ApprovalRequiredAIFunction(function);
                }

                agentTools.Add(function);
            }
        }

        if (allowWebSearch)
        {
            agentTools.Add(new HostedWebSearchTool());
        }

        return agentTools;
    }
}
