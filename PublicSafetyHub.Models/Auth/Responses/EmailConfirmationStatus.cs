namespace PublicSafetyHub.Models.Auth.Responses;

public static class EmailConfirmationStatus
{
    public const string QueryParameter = "emailConfirmation";

    public const string Confirmed = "confirmed";

    public const string Invalid = "invalid";

    public const string RequiredErrorCode = "email_confirmation_required";

    public const string SendFailedErrorCode = "email_confirmation_send_failed";

    public const string EmailAlreadyRegisteredErrorCode = "email_already_registered";
}
