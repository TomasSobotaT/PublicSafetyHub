using System.Security.Claims;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IAuthService
{
    Task<ApplicationResult<AuthorizationFlowResult>> PrepareAuthorizationAsync();

    ApplicationResult<ExternalAuthTransactionTicket> StartExternalLogin(string transactionId, string provider);

    Task<ExternalCallbackResult> HandleExternalCallbackAsync(string transactionId, string flow, string provider, string providerKey, string email, bool emailVerified, string hostedDomain);

    ApplicationResult<ExternalRegistrationResponse> GetExternalRegistration(string transactionId, string flow);

    Task<ApplicationResult<CompleteExternalRegistrationResponse>> CompleteExternalRegistrationAsync(string transactionId, CompleteExternalRegistrationRequest request);

    Task<ApplicationResult<AuthorizationFlowResult>> AuthorizeAsync();

    Task<ApplicationResult<NoValueResult>> ConfirmEmailAsync(string userId, string confirmationCode);

    Task<ApplicationResult<NoValueResult>> ResendEmailConfirmationAsync(ResendEmailConfirmationRequest request);

    Task<ApplicationResult<ClaimsPrincipal>> LoginAsync(string email, string password, string clientId, IEnumerable<string> scopes);

    Task<ApplicationResult<ClaimsPrincipal>> RefreshAsync(ClaimsPrincipal principal, IEnumerable<string> scopes);

    Task<ApplicationResult<NoValueResult>> LogoutAsync();

    Task<ApplicationResult<NoValueResult>> DeleteUserAsync(DeleteUserRequest deleteUserRequest);
}
