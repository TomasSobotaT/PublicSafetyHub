namespace PublicSafetyHub.AI.Services.Interfaces;

public interface IImageGenerationService
{
    Task<byte[]> GenerateImageAsync(string prompt);
}
