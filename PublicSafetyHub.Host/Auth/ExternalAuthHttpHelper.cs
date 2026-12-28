using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Core.Constants;
using PublicSafetyHub.Models.Web;
using PublicSafetyHub.Localization.Server.Auth;

namespace PublicSafetyHub.Host.Auth;

internal sealed class ExternalAuthHttpHelper(
    IAuthenticationSchemeProvider authenticationSchemeProvider,
    IAuthExternalTransactionService externalAuthTransactionService,
    IAuthOptions authOptions,
    IStringLocalizer<AuthMessages> localizer)
    : IExternalAuthHttpHelper
{
    private static readonly string[] ExpectedStartFields = [ExternalAuthConstants.TransactionIdProperty, ExternalAuthConstants.ProviderProperty];

    public bool ShouldRedirectToLoginOnExternalStartError(HttpRequest request)
    {
        var path = request.Path.Value?.TrimEnd('/').ToLowerInvariant();
        return HttpMethods.IsPost(request.Method)
            && path is ExternalAuthConstants.StartPath or ExternalAuthConstants.VersionedStartPath
            && (request.Headers["Sec-Fetch-Mode"] == "navigate" || request.GetTypedHeaders().Accept?.Any(value => value.MediaType == "text/html") == true);
    }

    public async Task<ApplicationResult<(string TransactionId, string Provider)>> ValidateAndReadStartRequestAsync(HttpRequest request)
    {
        SetNoReferrerPolicy(request.HttpContext);

        if (!WebSessionHttpHelper.HasTrustedOrigin(request, authOptions.Issuer))
        {
            return ResultHelper.Forbidden(localizer["Authorization_InvalidOrigin"]);
        }

        if (request.QueryString.HasValue)
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        IFormCollection form;

        try
        {
            form = await request.ReadFormAsync();
        }
        catch (Exception exception) when (exception is InvalidDataException or BadHttpRequestException)
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        if (form.Files.Count != 0 || form.Any(field => field.Value.Count != 1) || !new HashSet<string>(form.Keys, StringComparer.Ordinal).SetEquals(ExpectedStartFields))
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        var transactionId = form[ExternalAuthConstants.TransactionIdProperty].ToString();
        var provider = form[ExternalAuthConstants.ProviderProperty].ToString();

        var scheme = provider is ExternalAuthProviders.Google or ExternalAuthProviders.Microsoft or ExternalAuthProviders.GitHub or ExternalAuthProviders.Facebook
            ? await authenticationSchemeProvider.GetSchemeAsync(provider)
            : null;

        if (scheme is null)
        {
            return ResultHelper.Validation(localizer["Login_ExternalUnavailable"]);
        }

        return (transactionId, Provider: scheme.Name);
    }

    public AuthenticationProperties CreateChallengeProperties(ExternalAuthTransactionTicket ticket, string provider)
    {
        var properties = new AuthenticationProperties
        {
            RedirectUri = $"{ExternalAuthConstants.CallbackPath}?flow={ticket.Flow}"
        };

        properties.Items[ExternalAuthConstants.TransactionIdProperty] = ticket.TransactionId;
        properties.Items[ExternalAuthConstants.ProviderProperty] = provider;
        properties.Items[ExternalAuthConstants.FlowProperty] = ticket.Flow;

        return properties;
    }

    public Task<ExternalCallbackData> ReadCallbackFromQueryAsync(HttpContext context, string flow)
    {
        var singleFlow = context.Request.Query[ExternalAuthConstants.FlowProperty].Count == 1 ? flow : null;
        return ReadAndValidateCallbackAsync(context, singleFlow);
    }

    public async Task<ExternalCallbackData> ReadAndValidateCallbackAsync(HttpContext context, string flow)
    {
        SetNoReferrerPolicy(context);

        if (string.IsNullOrWhiteSpace(flow))
        {
            return null;
        }

        var authResult = await context.AuthenticateAsync(IdentityConstants.ExternalScheme);

        if (!TryReadMatchingAttempt(authResult, flow, out var transactionId, out var provider))
        {
            return null;
        }

        var callback = provider switch
        {
            ExternalAuthProviders.Google => ReadGoogleIdentity(authResult.Principal),
            ExternalAuthProviders.Microsoft or ExternalAuthProviders.GitHub or ExternalAuthProviders.Facebook => ReadOAuthIdentity(authResult.Principal),
            _ => null
        };

        if (string.IsNullOrWhiteSpace(callback?.ProviderKey))
        {
            return null;
        }

        callback.TransactionId = transactionId;
        callback.Flow = flow;
        callback.Provider = provider;

        return callback;
    }

    private static bool TryReadMatchingAttempt(AuthenticateResult authResult, string flow, out string transactionId, out string provider)
    {
        transactionId = null;
        provider = null;

        if (!authResult.Succeeded || authResult.Principal is null)
        {
            return false;
        }

        if (!TryReadAttempt(authResult.Properties, out var cookieTransactionId, out var cookieFlow, out var cookieProvider) || cookieFlow != flow)
        {
            return false;
        }

        transactionId = cookieTransactionId;
        provider = cookieProvider;

        return true;
    }

    private static ExternalCallbackData ReadGoogleIdentity(ClaimsPrincipal principal)
    {
        return new ExternalCallbackData
        {
            ProviderKey = principal.FindFirst("sub")?.Value,
            Email = principal.FindFirst("email")?.Value,
            EmailVerified = bool.TryParse(principal.FindFirst("email_verified")?.Value, out var verified) && verified,
            HostedDomain = principal.FindFirst("hd")?.Value
        };
    }

    private static ExternalCallbackData ReadOAuthIdentity(ClaimsPrincipal principal)
    {
        return new ExternalCallbackData
        {
            ProviderKey = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            Email = principal.FindFirst(ClaimTypes.Email)?.Value,
            EmailVerified = false
        };
    }

    public async Task<ApplicationResult<string>> ReadTrustedExternalTransactionIdAsync(HttpContext context, string flow)
    {
        SetNoReferrerPolicy(context);

        if (!WebSessionHttpHelper.HasTrustedOrigin(context.Request, authOptions.Issuer))
        {
            return ResultHelper.Forbidden(localizer["Authorization_InvalidOrigin"]);
        }

        var callback = await ReadAndValidateCallbackAsync(context, flow);

        if (callback is null)
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        return callback.TransactionId;
    }

    private static bool TryReadAttempt(AuthenticationProperties properties, out string transactionId, out string flow, out string provider)
    {
        transactionId = null;
        flow = null;
        provider = null;

        return properties is not null
            && properties.Items.TryGetValue(ExternalAuthConstants.ProviderProperty, out provider)
            && !string.IsNullOrWhiteSpace(provider)
            && properties.Items.TryGetValue(ExternalAuthConstants.TransactionIdProperty, out transactionId)
            && !string.IsNullOrWhiteSpace(transactionId)
            && properties.Items.TryGetValue(ExternalAuthConstants.FlowProperty, out flow)
            && !string.IsNullOrWhiteSpace(flow);
    }

    public OpenIdConnectEvents CreateGoogleEvents()
    {
        return new OpenIdConnectEvents
        {
            OnTicketReceived = context =>
            {
                if (!TryReadAttempt(context.Properties, out _, out _, out var provider) || context.Scheme.Name != provider)
                {
                    HandleProviderFailure(context.HttpContext, context.Properties, context.Scheme.Name, ExternalAuthConstants.FailedError);
                    context.HandleResponse();
                }

                return Task.CompletedTask;
            },
            OnAccessDenied = context =>
            {
                HandleProviderFailure(context.HttpContext, context.Properties, context.Scheme.Name, ExternalAuthConstants.CancelledError);
                context.HandleResponse();
                return Task.CompletedTask;
            },
            OnRemoteFailure = context =>
            {
                HandleProviderFailure(context.HttpContext, context.Properties, context.Scheme.Name, ExternalAuthConstants.FailedError);
                context.HandleResponse();
                return Task.CompletedTask;
            }
        };
    }

    public OAuthEvents CreateFacebookEvents()
    {
        return new OAuthEvents
        {
            OnTicketReceived = context =>
            {
                if (!TryReadAttempt(context.Properties, out _, out _, out var provider) || context.Scheme.Name != provider)
                {
                    HandleProviderFailure(context.HttpContext, context.Properties, context.Scheme.Name, ExternalAuthConstants.FailedError);
                    context.HandleResponse();
                }

                return Task.CompletedTask;
            },
            OnAccessDenied = context =>
            {
                HandleProviderFailure(context.HttpContext, context.Properties, context.Scheme.Name, ExternalAuthConstants.CancelledError);
                context.HandleResponse();
                return Task.CompletedTask;
            },
            OnRemoteFailure = context =>
            {
                HandleProviderFailure(context.HttpContext, context.Properties, context.Scheme.Name, ExternalAuthConstants.FailedError);
                context.HandleResponse();
                return Task.CompletedTask;
            }
        };
    }

    public string BuildLoginErrorRedirectUrl(string errorCode)
    {
        return $"{AccountUrl.Login}?{ExternalAuthConstants.ErrorQueryParameter}={errorCode}";
    }

    private static void SetNoReferrerPolicy(HttpContext context)
    {
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
    }

    private void HandleProviderFailure(HttpContext context, AuthenticationProperties properties, string scheme, string errorCode)
    {
        context.Response.Headers.CacheControl = "no-store";
        SetNoReferrerPolicy(context);

        if (TryReadAttempt(properties, out var transactionId, out var flow, out var provider) && scheme == provider)
        {
            externalAuthTransactionService.TryRemoveTransaction(transactionId, flow);
        }

        context.Response.Redirect(BuildLoginErrorRedirectUrl(errorCode));
    }
}
