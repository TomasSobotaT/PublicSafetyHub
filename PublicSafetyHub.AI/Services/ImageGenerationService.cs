using OpenAI;
using OpenAI.Images;
using PublicSafetyHub.AI.Services.Interfaces;
using PublicSafetyHub.Core.Configurations;

namespace PublicSafetyHub.AI.Services;

public class ImageGenerationService(OpenAIClient openAiClient, IOpenAiOptions openAiOptions) : IImageGenerationService
{
    public async Task<byte[]> GenerateImageAsync(string prompt)
    {
        var imageClient = openAiClient.GetImageClient(openAiOptions.ImageModel);
        // The installed OpenAI SDK marks W1536xH1024 as experimental.
#pragma warning disable OPENAI001
        var options = new ImageGenerationOptions
        {
            Size = GeneratedImageSize.W1536xH1024,
            Quality = GeneratedImageQuality.MediumQuality,
            OutputFileFormat = GeneratedImageFileFormat.Webp,
            ResponseFormat = GeneratedImageFormat.Bytes
        };
#pragma warning restore OPENAI001

        var result = await imageClient.GenerateImageAsync(prompt, options);
        return result.Value.ImageBytes.ToArray();
    }
}
