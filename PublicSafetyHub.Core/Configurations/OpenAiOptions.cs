using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class OpenAiOptions : IOpenAiOptions
{
    public string ApiKey { get; set; }

    [Required]
    public string EmbeddingModel { get; set; }

    [Required]
    public string ChatModel { get; set; }

    [Required]
    public string ImageModel { get; set; }
}
