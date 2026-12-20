using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class EmailOptions : IEmailOptions
{
    [Required]
    public SmtpOptions Smtp { get; set; }

    [Required]
    public ImapOptions Imap { get; set; }
}
