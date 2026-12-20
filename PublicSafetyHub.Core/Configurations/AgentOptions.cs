using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class AgentOptions : IAgentOptions
{
    [Required]
    public string Name { get; set; }

    [Required]
    public string Description { get; set; }

    [Required]
    public string Instructions { get; set; }
}
