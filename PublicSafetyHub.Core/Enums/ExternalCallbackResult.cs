namespace PublicSafetyHub.Core.Enums;

public enum ExternalCallbackResult
{
    ReadyToAuthorize = 1,
    RegistrationRequired = 2,
    UnavailableAccount = 3,
    EmailConfirmationRequired = 4,
    InvalidTransaction = 5,
    InvalidCallback = 6
}
