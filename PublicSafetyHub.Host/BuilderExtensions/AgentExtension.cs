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
        public IServiceCollection AddAgents()
        {
            var agentNames = new[] { AgentNames.SearchAgent, AgentNames.InternalAgent };

            foreach (var agentName in agentNames)
            {
                services.AddKeyedScoped<IAgent>(agentName, (provider, key) =>
                {
                    var configuration = provider.GetRequiredService<IConfiguration>();
                    var agentOptions = configuration.GetRequiredSection($"ChatOptions:{key}").Get<AgentOptions>() ?? throw new InvalidOperationException($"Agent configuration '{key}' is missing.");
                    var openAiOptions = provider.GetRequiredService<IOpenAiOptions>();

                    return new Agent(
                        provider.GetRequiredService<OpenAIClient>(),
                        agentOptions,
                        openAiOptions.ChatModel,
                        provider.GetRequiredService<ILoggerFactory>());
                });
            }

            return services;
        }
    }
}
/*  */