namespace PublicSafetyHub.Core.Configurations;

public interface IOpenAiOptions
{
    string ApiKey { get; }

    string EmbeddingModel { get; }

    string ChatModel { get; }

    string ImageModel { get; }
}
