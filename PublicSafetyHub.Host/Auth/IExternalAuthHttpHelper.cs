using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Base.Results;

namespace PublicSafetyHub.Host.Auth;

public interface IExternalAuthHttpHelper
{
    bool ShouldRedirectToLoginOnExternalStartError(HttpRequest request);

    Task<ApplicationResult<(string TransactionId, string Provider)>> ValidateAndReadStartRequestAsync(HttpRequest request);

    AuthenticationProperties CreateChallengeProperties(ExternalAuthTransactionTicket ticket, string provider);

    Task<ExternalCallbackData> ReadCallbackFromQueryAsync(HttpContext context, string flow);

    Task<ExternalCallbackData> ReadAndValidateCallbackAsync(HttpContext context, string flow);

    Task<ApplicationResult<string>> ReadTrustedExternalTransactionIdAsync(HttpContext context, string flow);

    OpenIdConnectEvents CreateGoogleEvents();

    OAuthEvents CreateFacebookEvents();

    string BuildLoginErrorRedirectUrl(string errorCode);
}
