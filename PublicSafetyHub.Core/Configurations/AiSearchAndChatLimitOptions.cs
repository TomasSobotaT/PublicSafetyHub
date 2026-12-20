using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class AiSearchAndChatLimitOptions
{
    [Required, Range(-1, int.MaxValue)]
    public int? SemanticSearchPerHour { get; set; }

    [Required, Range(-1, int.MaxValue)]
    public int? ChatPerHour { get; set; }

}
