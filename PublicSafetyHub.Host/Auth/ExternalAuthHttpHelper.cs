using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Constants;
using PublicSafetyHub.Models.Web;
using PublicSafetyHub.Localization.Server.Auth;

namespace PublicSafetyHub.Host.Auth;

internal static class ExternalAuthHttpHelper
{
    private static readonly string[] ExpectedStartFields = [ExternalAuthConstants.TransactionIdProperty, ExternalAuthConstants.ProviderProperty];

    public static bool IsGoogleConfigured(IGoogleAuthOptions options)
    {
        return !string.IsNullOrWhiteSpace(options.ClientId) && !string.IsNullOrWhiteSpace(options.ClientSecret);
    }

    public static bool ShouldRedirectToLoginOnExternalStartError(HttpRequest request)
    {
        var path = request.Path.Value?.TrimEnd('/').ToLowerInvariant();
        return HttpMethods.IsPost(request.Method)
            && path is ExternalAuthConstants.StartPath or ExternalAuthConstants.VersionedStartPath
            && (request.Headers["Sec-Fetch-Mode"] == "navigate" || request.GetTypedHeaders().Accept?.Any(value => value.MediaType == "text/html") == true);
    }

    public static async Task<ApplicationResult<(string TransactionId, string Provider)>> ValidateAndReadStartRequestAsync(
        HttpRequest request,
        string issuer,
        IAuthenticationSchemeProvider authenticationSchemeProvider,
        IStringLocalizer<AuthMessages> localizer)
    {
        SetNoReferrerPolicy(request.HttpContext);

        if (!WebSessionHttpHelper.HasTrustedOrigin(request, issuer))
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

        var scheme = provider == ExternalAuthProviders.Google
            ? await authenticationSchemeProvider.GetSchemeAsync(ExternalAuthProviders.Google)
            : null;

        if (scheme is null)
        {
            return ResultHelper.Validation(localizer["Login_ExternalUnavailable"]);
        }

        return (transactionId, Provider: scheme.Name);
    }

    public static AuthenticationProperties CreateChallengeProperties(ExternalAuthTransactionTicket ticket, string provider)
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

    public static async Task<ExternalCallbackData> ReadAndValidateCallbackAsync(HttpContext context, string flow)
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

    public static async Task<ApplicationResult<string>> ReadTrustedExternalTransactionIdAsync(HttpContext context, string issuer, string flow, IStringLocalizer<AuthMessages> localizer)
    {
        SetNoReferrerPolicy(context);

        if (!WebSessionHttpHelper.HasTrustedOrigin(context.Request, issuer))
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

    public static OpenIdConnectEvents CreateGoogleEvents()
    {
        return new OpenIdConnectEvents
        {
            OnTicketReceived = context =>
            {
                // Před uložením cookie ověříme, že odpověděla služba vybraná na začátku přihlášení.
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

    public static string BuildLoginErrorRedirectUrl(string errorCode)
    {
        return $"{AccountUrl.Login}?{ExternalAuthConstants.ErrorQueryParameter}={errorCode}";
    }

    private static void SetNoReferrerPolicy(HttpContext context)
    {
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
    }

    private static void HandleProviderFailure(HttpContext context, AuthenticationProperties properties, string scheme, string errorCode)
    {
        context.Response.Headers.CacheControl = "no-store";
        SetNoReferrerPolicy(context);

        if (TryReadAttempt(properties, out var transactionId, out var flow, out var provider) && scheme == provider)
        {
            var transactions = context.RequestServices.GetRequiredService<IAuthExternalTransactionService>();
            transactions.TryRemoveTransaction(transactionId, flow);
        }

        context.Response.Redirect(BuildLoginErrorRedirectUrl(errorCode));
    }
}
