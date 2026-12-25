using OpenIddict.Abstractions;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IAuthExternalTransactionService
{
    ExternalAuthTransactionTicket CreateTransaction(OpenIddictRequest request, AuthTransactionPurpose purpose, string provider);

    bool TryCompleteCallback(string transactionId, string flow, string provider, int userId, string securityStamp);

    bool TryMoveToRegistrationConsent(string transactionId, string flow, string provider, string providerKey, string email, bool emailVerified, string hostedDomain);

    bool TryBeginAccountCreation(string transactionId, string flow, string provider, ExternalAuthTransactionPhase expectedPhase);

    bool TryFinishAccountCreation(string transactionId, string flow, int userId, string securityStamp);

    bool TryGetRegistration(string transactionId, string flow, out ExternalRegistrationInfo registration);

    bool TryCompleteRegistration(string transactionId, string flow, int userId, string securityStamp);

    bool TryConsumeReadyAuthorization(string transactionId, string flow, out OpenIddictRequest request, out int userId, out string securityStamp, out string provider);

    bool TryRemoveTransaction(string transactionId, string flow = null);
}
