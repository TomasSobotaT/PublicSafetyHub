using OpenIddict.Abstractions;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IAuthExternalTransactionService
{
    ExternalAuthTransactionTicket CreateTransaction(OpenIddictRequest request, AuthTransactionPurpose purpose, string provider);

    bool TryCompleteCallback(string transactionId, string flow, string provider, int userId, string securityStamp);

    bool TryMoveToRegistrationConsent(ExternalCallbackData callback);

    bool TryBeginAccountCreation(string transactionId, string flow, string provider, ExternalAuthTransactionPhase expectedPhase);

    bool TryFinishAccountCreation(string transactionId, string flow, int userId, string securityStamp);

    bool TryGetRegistration(string transactionId, string flow, out ExternalRegistrationInfo registration);

    bool TryCreateEmailConfirmation(string transactionId, string flow, string email, out string confirmationId, out string confirmationCode);

    bool TryConsumeEmailConfirmation(string confirmationId, string confirmationCode, out ExternalRegistrationInfo registration);

    bool TryRemoveEmailConfirmation(string confirmationId);

    bool TryCancelRegistration(string transactionId, string flow);

    bool TryResumeExternalAuthorization(ExternalCallbackData callback, out OpenIddictRequest originalRequest, out ExternalAuthorizationResult authorization);

    bool TryRemoveTransaction(string transactionId, string flow);
}
