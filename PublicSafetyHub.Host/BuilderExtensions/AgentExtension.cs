using OpenAI;
using PublicSafetyHub.AI.Agents;
using PublicSafetyHub.AI.Agents.Interfaces;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Constants;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class AgentExtension
{
    extension(IServiceCollection services)
    {
        public void AddAgents()
        {
            foreach (var agentName in AgentNames.All)
            {
                services.AddKeyedScoped<IAgent>(agentName, (provider, key) =>
                {
                    var configuration = provider.GetRequiredService<IConfiguration>();
                    var agentOptions = configuration.GetRequiredSection($"ChatOptions:{key}").Get<AgentOptions>() ?? throw new InvalidOperationException($"Agent configuration '{key}' is missing.");
                    var openAiOptions = provider.GetRequiredService<IOpenAiOptions>();

                    return new Agent(
                        new Lazy<OpenAIClient>(provider.GetRequiredService<OpenAIClient>),
                        agentOptions,
                        openAiOptions.ChatModel,
                        provider.GetRequiredService<ILoggerFactory>());
                });
            }
        }
    }
}