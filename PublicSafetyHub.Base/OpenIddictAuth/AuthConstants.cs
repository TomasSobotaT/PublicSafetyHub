namespace PublicSafetyHub.Base.OpenIddictAuth;

public static class AuthConstants
{
    public const string ApiScope = "public-safety-hub-api";

    public const string ApiResource = "public-safety-hub-api";

    // Samostatný OAuth klient určuje, kdy má Host refresh token uložit k webové relaci.
    public const string WebClientId = "public-safety-hub-web";

    public const string SecurityStampClaim = "auth_security_stamp";
}
