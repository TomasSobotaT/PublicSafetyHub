namespace PublicSafetyHub.Models.Auth.Responses;

public static class EmailConfirmationStatus
{
    public const string QueryParameter = "potvrzeni-emailu";
    public const string Confirmed = "potvrzeno";
    public const string Invalid = "neplatne";
    public const string RequiredErrorCode = "email_confirmation_required";
}
