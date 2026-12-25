namespace PublicSafetyHub.Core.Enums;

public enum ExternalAuthTransactionPhase
{
    WaitingForProvider = 1,
    WaitingForRegistrationConsent = 2,
    ReadyToAuthorize = 3,
    CreatingAccount = 4
}
