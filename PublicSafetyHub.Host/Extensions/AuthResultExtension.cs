using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Server.AspNetCore;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Host.Auth;
using PublicSafetyHub.Models.Auth.Responses;
using PublicSafetyHub.Models.Web;

namespace PublicSafetyHub.Host.Extensions;

public static class AuthResultExtension
{
    extension(ExternalCallbackResult result)
    {
        public async Task<LocalRedirectResult> ToLocalRedirectResultAsync(HttpContext context, string flow, IExternalAuthHttpHelper externalAuthHttpHelper)
        {
            if (result is ExternalCallbackResult.UnavailableAccount or ExternalCallbackResult.EmailConfirmationRequired)
            {
                await context.SignOutAsync(Microsoft.AspNetCore.Identity.IdentityConstants.ExternalScheme);
            }

            var url = result switch
            {
                ExternalCallbackResult.ReadyToAuthorize => AccountUrl.BuildResumeUrl(flow),
                ExternalCallbackResult.RegistrationRequired => $"{AccountUrl.ExternalRegister}?flow={flow}",
                ExternalCallbackResult.InvalidTransaction => externalAuthHttpHelper.BuildLoginErrorRedirectUrl(ExternalAuthConstants.ExpiredError),
                _ => externalAuthHttpHelper.BuildLoginErrorRedirectUrl(ExternalAuthConstants.FailedError)
            };

            return new LocalRedirectResult(url);
        }
    }

    extension(TokenExchangeResult result)
    {
        public IActionResult ToOpenIddictActionResult()
        {
            return CreateProtocolResponse(result.Principal, result.Error, result.ErrorDescription);
        }
    }

    extension(ApplicationResult<AuthorizationFlowResult> result)
    {
        public IActionResult ToOpenIddictActionResult()
        {
            if (!result.IsSuccess)
            {
                return result.ToActionResult();
            }

            var authorization = result.Value;

            if (authorization.IsRegistrationCreated)
            {
                ApplicationResult<NoValueResult> registration = NoValueResult.Value;
                return registration.ToActionResult();
            }

            if (authorization.Error is not null || authorization.Principal is not null)
            {
                return CreateProtocolResponse(authorization.Principal, authorization.Error, authorization.ErrorDescription);
            }

            ApplicationResult<AuthorizationTransactionResponse> transaction = new AuthorizationTransactionResponse
            {
                TransactionId = authorization.TransactionId

            };

            return transaction.ToActionResult();
        }
    }

    private static IActionResult CreateProtocolResponse(ClaimsPrincipal principal, string error, string description)
    {
        const string scheme = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme;

        if (error is null)
        {
            return new SignInResult(scheme, principal);
        }

        return new ForbidResult([scheme], new AuthenticationProperties(new Dictionary<string, string>
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description
        }));
    }
}
