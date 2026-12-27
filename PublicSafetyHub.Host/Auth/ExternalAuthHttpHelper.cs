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

        if (!TryGetMatchingExternalTransactionId(authResult, flow, out var transactionId))
        {
            return null;
        }

        var principal = authResult.Principal;
        var providerKey = principal.FindFirst("sub")?.Value;

        if (string.IsNullOrWhiteSpace(providerKey))
        {
            return null;
        }

        return new ExternalCallbackData
        {
            TransactionId = transactionId,
            Flow = flow,
            Provider = ExternalAuthProviders.Google,
            ProviderKey = providerKey,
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

    private static bool TryGetMatchingExternalTransactionId(AuthenticateResult authResult, string flow, out string transactionId)
    {
        transactionId = null;

        if (!authResult.Succeeded || authResult.Principal is null || !TryReadAttempt(authResult.Properties, out var cookieTransactionId, out var cookieFlow) || cookieFlow != flow)
        {
            return false;
        }

        transactionId = cookieTransactionId;
        return true;
    }

    private static bool TryReadAttempt(AuthenticationProperties properties, out string transactionId, out string flow)
    {
        transactionId = null;
        flow = null;

        return properties is not null
            && properties.Items.TryGetValue(ExternalAuthConstants.ProviderProperty, out var provider)
            && provider == ExternalAuthProviders.Google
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
                if (context.Scheme.Name != ExternalAuthProviders.Google ||
                    !TryReadAttempt(context.Properties, out _, out _))
                {
                    HandleProviderFailure(context.HttpContext, context.Properties, ExternalAuthConstants.FailedError);
                    context.HandleResponse();
                }

                return Task.CompletedTask;
            },
            OnAccessDenied = context =>
            {
                HandleProviderFailure(context.HttpContext, context.Properties, ExternalAuthConstants.CancelledError);
                context.HandleResponse();
                return Task.CompletedTask;
            },
            OnRemoteFailure = context =>
            {
                HandleProviderFailure(context.HttpContext, context.Properties, ExternalAuthConstants.FailedError);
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

    private static void HandleProviderFailure(HttpContext context, AuthenticationProperties properties, string errorCode)
    {
        context.Response.Headers.CacheControl = "no-store";
        SetNoReferrerPolicy(context);

        if (TryReadAttempt(properties, out var transactionId, out var flow))
        {
            var transactions = context.RequestServices.GetRequiredService<IAuthExternalTransactionService>();
            transactions.TryRemoveTransaction(transactionId, flow);
        }

        context.Response.Redirect(BuildLoginErrorRedirectUrl(errorCode));
    }
}
