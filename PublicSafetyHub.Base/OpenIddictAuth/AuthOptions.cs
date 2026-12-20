using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Base.OpenIddictAuth;

public class AuthOptions : IAuthOptions
{
    [Required]
    [Url]
    public string Issuer { get; set; }

    [Required]
    [MinLength(1)]
    public AuthClientOptions[] Clients { get; set; }

    [Range(1, 60)]
    public int AccessTokenMinutes { get; set; }

    [Range(1, 90)]
    public int RefreshTokenDays { get; set; }

    public string SigningPrivateKey { get; set; }

    public string EncryptionKey { get; set; }
}
