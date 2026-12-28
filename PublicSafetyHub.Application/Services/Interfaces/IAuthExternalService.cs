using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IAuthExternalService
{
    ApplicationResult<ExternalAuthTransactionTicket> StartExternalLogin(string transactionId, string provider);

    Task<ExternalCallbackResult> HandleExternalCallbackAsync(ExternalCallbackData callback);

    ApplicationResult<ExternalRegistrationResponse> GetExternalRegistration(string transactionId, string flow);

    Task<ApplicationResult<RequestExternalEmailConfirmationResponse>> RequestExternalEmailConfirmationAsync(string transactionId, CompleteExternalRegistrationRequest request);

    Task<ApplicationResult<NoValueResult>> ConfirmExternalEmailAsync(ConfirmExternalEmailRequest request);

    Task<ApplicationResult<CompleteExternalRegistrationResponse>> CompleteExternalRegistrationAsync(string transactionId, CompleteExternalRegistrationRequest request);

    ApplicationResult<NoValueResult> CancelExternalRegistration(string transactionId, string flow);
}
