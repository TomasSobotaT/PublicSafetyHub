using OpenAI;
using OpenAI.Images;
using PublicSafetyHub.AI.Services.Interfaces;
using PublicSafetyHub.Core.Configurations;

namespace PublicSafetyHub.AI.Services;

public class ImageGenerationService(Lazy<OpenAIClient> openAiClient, IOpenAiOptions openAiOptions) : IImageGenerationService
{
    public async Task<byte[]> GenerateImageAsync(string prompt)
    {
        var imageClient = openAiClient.Value.GetImageClient(openAiOptions.ImageModel);

#pragma warning disable OPENAI001
        var options = new ImageGenerationOptions
        {
            Size = GeneratedImageSize.W1536xH1024,
            Quality = GeneratedImageQuality.MediumQuality,
            OutputFileFormat = GeneratedImageFileFormat.Webp
        };
#pragma warning restore OPENAI001

        var result = await imageClient.GenerateImageAsync(prompt, options);
        return result.Value.ImageBytes?.ToArray();
    }
}
