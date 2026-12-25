using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IAuthExternalService
{
    ApplicationResult<ExternalAuthTransactionTicket> StartExternalLogin(string transactionId, string provider);

    Task<ExternalCallbackResult> HandleExternalCallbackAsync(string transactionId, string flow, string provider, string providerKey, string email, bool emailVerified, string hostedDomain);

    ApplicationResult<ExternalRegistrationResponse> GetExternalRegistration(string transactionId, string flow);

    Task<ApplicationResult<CompleteExternalRegistrationResponse>> CompleteExternalRegistrationAsync(string transactionId, CompleteExternalRegistrationRequest request);
}
