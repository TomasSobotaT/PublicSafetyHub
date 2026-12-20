using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace PublicSafetyHub.Core.Configurations;

public class AiLimitOptions : IAiLimitOptions
{
    public bool Enabled { get; set; }

    [Required, ValidateObjectMembers]
    public AiSearchAndChatLimitOptions Anonymous { get; set; }

    [Required, ValidateObjectMembers]
    public AiSearchAndChatLimitOptions Authenticated { get; set; }

    [Required, ValidateObjectMembers]
    public AiSearchAndChatLimitOptions PowerUser { get; set; }

    [Required, ValidateObjectMembers]
    public AiSearchAndChatLimitOptions Admin { get; set; }

    [Required, ValidateObjectMembers]
    public AiSearchAndChatLimitOptions AnonymousIp { get; set; }
}
