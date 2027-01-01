using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using OpenAI;
using OpenAI.Responses;
using PublicSafetyHub.AI.Agents.Interfaces;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.AI.Helpers;
using PublicSafetyHub.AI.Tools;
using PublicSafetyHub.AI.Tools.Interfaces;

namespace PublicSafetyHub.AI.Agents;

public class Agent(Lazy<OpenAIClient> openAiClient, IAgentOptions agentOptions, string model, ILoggerFactory loggerFactory) : IAgent
{
    public AIAgent CreateAgent(IEnumerable<IAgentTool> tools, bool allowWebSearch = false)
    {
        var agentTools = AgentToolBuilder.CreateTools(tools, allowWebSearch);

        // The installed OpenAI SDK marks the Responses client as experimental.
#pragma warning disable OPENAI001
        return openAiClient.Value.GetResponsesClient().AsAIAgent(
            model: model,
            instructions: agentOptions.Instructions,
            name: agentOptions.Name,
            description: agentOptions.Description,
            tools: agentTools,
            loggerFactory: loggerFactory);
#pragma warning restore OPENAI001
    }

    public IAgentTool CreateAgentAsTool(IEnumerable<IAgentTool> tools, bool allowWebSearch = false)
    {
        var agent = CreateAgent(tools, allowWebSearch);
        return new AgentToolAdapter(agent);
    }
}
