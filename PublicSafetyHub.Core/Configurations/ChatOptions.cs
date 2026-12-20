using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class ChatOptions : IChatOptions
{
    [Range(1, 100000)]
    public int MaxQueryLength { get; set; }
}
