using Microsoft.Extensions.AI;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.ML.Tokenizers;
using OpenAI;
using PublicSafetyHub.AI.Services;
using PublicSafetyHub.AI.Services.Interfaces;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Core.Configurations;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class AiServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public void AddAiRegistration()
        {
            services.TryAddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(provider =>
            {
                var openAiOptions = provider.GetRequiredService<IOpenAiOptions>();
                return provider.GetRequiredService<OpenAIClient>()
                    .GetEmbeddingClient(openAiOptions.EmbeddingModel)
                    .AsIEmbeddingGenerator();
            });

            services.TryAddSingleton<Tokenizer>(provider =>
            {
                var openAiOptions = provider.GetRequiredService<IOpenAiOptions>();
                return TiktokenTokenizer.CreateForModel(openAiOptions.EmbeddingModel);
            });

            services.TryAddSingleton<Lazy<IEmbeddingGenerator<string, Embedding<float>>>>(provider => new Lazy<IEmbeddingGenerator<string, Embedding<float>>>(provider.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>));
            services.TryAddSingleton<Lazy<Tokenizer>>(provider => new Lazy<Tokenizer>(provider.GetRequiredService<Tokenizer>));
            services.TryAddSingleton<Lazy<OpenAIClient>>(provider => new Lazy<OpenAIClient>(provider.GetRequiredService<OpenAIClient>));
            services.TryAddScoped<IEmbeddingService, EmbeddingService>();
            services.TryAddScoped<IImageGenerationService, ImageGenerationService>();

            services.TryAddKeyedSingleton<IMemoryCache>(typeof(SearchEmbeddingService), (_, _) => new MemoryCache(new MemoryCacheOptions { SizeLimit = 5000 }));
        }
    }
}
