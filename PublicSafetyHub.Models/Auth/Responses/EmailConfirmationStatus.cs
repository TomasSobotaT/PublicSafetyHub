namespace PublicSafetyHub.Models.Auth.Responses;

public static class EmailConfirmationStatus
{
    public const string QueryParameter = "potvrzeni-emailu";

    public const string Confirmed = "potvrzeno";

    public const string Invalid = "neplatne";

    public const string RequiredErrorCode = "email_confirmation_required";

    public const string SendFailedErrorCode = "email_confirmation_send_failed";

    public const string EmailAlreadyRegisteredErrorCode = "email_already_registered";
}
