using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Core.Configurations;

namespace PublicSafetyHub.Host.Auth;

internal static class ExternalAuthHttpHelper
{
    private static readonly string[] ExpectedStartFields = [ExternalAuthConstants.TransactionIdProperty, ExternalAuthConstants.ProviderProperty];

    public static async Task<ApplicationResult<(string TransactionId, string Provider)>> ValidateAndReadStartRequestAsync(HttpRequest request, string issuer, IGoogleAuthOptions googleAuthOptions)
    {
        request.HttpContext.Response.Headers["Referrer-Policy"] = "no-referrer";

        if (!request.IsHttps || !WebSessionHttpHelper.HasTrustedOrigin(request, issuer))
        {
            return ResultHelper.Forbidden("Invalid request origin.");
        }

        if (request.QueryString.HasValue)
        {
            return ResultHelper.Validation("Invalid external login request.");
        }

        IFormCollection form;

        try
        {
            form = await request.ReadFormAsync();
        }
        catch (Exception exception) when (exception is InvalidDataException or BadHttpRequestException)
        {
            return ResultHelper.Validation("Invalid external login request.");
        }

        if (form.Files.Count != 0 || form.Any(field => field.Value.Count != 1) || !new HashSet<string>(form.Keys, StringComparer.Ordinal).SetEquals(ExpectedStartFields))
        {
            return ResultHelper.Validation("Invalid external login request.");
        }

        var transactionId = form[ExternalAuthConstants.TransactionIdProperty].ToString();
        var provider = form[ExternalAuthConstants.ProviderProperty].ToString();

        if (!IsProviderConfigured(provider, googleAuthOptions))
        {
            return ResultHelper.Validation("Invalid external login provider.");
        }

        return (transactionId, provider);
    }

    public static AuthenticationProperties CreateChallengeProperties(ExternalAuthTransactionTicket ticket, string provider)
    {
        var properties = new AuthenticationProperties
        {
            RedirectUri = $"{ExternalAuthConstants.CallbackPath}?flow={ticket.Flow}"
        };
        properties.Items[ExternalAuthConstants.TransactionIdProperty] = ticket.TransactionId;
        properties.Items[ExternalAuthConstants.ProviderProperty] = provider;

        return properties;
    }

    public static async Task<ApplicationResult<ExternalCallbackData>> ReadAndValidateCallbackAsync(HttpContext context, string flow)
    {
        context.Response.Headers["Referrer-Policy"] = "no-referrer";

        var authResult = await context.AuthenticateAsync(IdentityConstants.ExternalScheme);

        if (!authResult.Succeeded || authResult.Principal is null || authResult.Properties is null)
        {
            return ResultHelper.Unauthorized("External authentication failed.");
        }

        if (!authResult.Properties.Items.TryGetValue(ExternalAuthConstants.TransactionIdProperty, out var transactionId) ||
            !authResult.Properties.Items.TryGetValue(ExternalAuthConstants.ProviderProperty, out var provider))
        {
            return ResultHelper.Validation("Invalid external authentication state.");
        }

        if (provider != ExternalAuthConstants.GoogleProvider)
        {
            return ResultHelper.Validation("Invalid external login provider.");
        }

        var principal = authResult.Principal;
        var providerKey = principal.FindFirst("sub")?.Value;

        if (string.IsNullOrWhiteSpace(providerKey) || string.IsNullOrWhiteSpace(flow))
        {
            return ResultHelper.Validation("Invalid external identity.");
        }

        var email = principal.FindFirst("email")?.Value;
        var emailVerifiedRaw = principal.FindFirst("email_verified")?.Value;
        var emailVerified = bool.TryParse(emailVerifiedRaw, out var parsed) && parsed;
        var hostedDomain = principal.FindFirst("hd")?.Value;

        return new ExternalCallbackData
        {
            TransactionId = transactionId,
            Flow = flow,
            Provider = provider,
            ProviderKey = providerKey,
            Email = email,
            EmailVerified = emailVerified,
            HostedDomain = hostedDomain
        };
    }

    public static async Task<ApplicationResult<string>> ReadTrustedExternalTransactionIdAsync(HttpContext context, string issuer)
    {
        context.Response.Headers["Referrer-Policy"] = "no-referrer";

        if (!context.Request.IsHttps || !WebSessionHttpHelper.HasTrustedOrigin(context.Request, issuer))
        {
            return ResultHelper.Forbidden("Invalid request origin.");
        }

        return await ReadExternalTransactionIdAsync(context);
    }

    public static async Task<string> ReadExternalTransactionIdAsync(HttpContext context)
    {
        context.Response.Headers["Referrer-Policy"] = "no-referrer";

        var authResult = await context.AuthenticateAsync(IdentityConstants.ExternalScheme);

        if (!authResult.Succeeded || authResult.Properties?.Items is null)
        {
            return null;
        }

        return authResult.Properties.Items.TryGetValue(ExternalAuthConstants.TransactionIdProperty, out var transactionId)
            ? transactionId
            : null;
    }

    public static async Task ClearExternalAuthStateAsync(HttpContext context, IAuthExternalTransactionService externalAuthTransactionService, AuthenticationProperties properties = null, string flow = null)
    {
        if (properties?.Items is not null && properties.Items.TryGetValue(ExternalAuthConstants.TransactionIdProperty, out var transactionId))
        {
            externalAuthTransactionService.TryRemoveTransaction(transactionId, flow);
        }
        else
        {
            var authResult = await context.AuthenticateAsync(IdentityConstants.ExternalScheme);

            if (authResult.Properties?.Items is not null && authResult.Properties.Items.TryGetValue(ExternalAuthConstants.TransactionIdProperty, out var cookieTransactionId))
            {
                externalAuthTransactionService.TryRemoveTransaction(cookieTransactionId, flow);
            }
        }

        await context.SignOutAsync(IdentityConstants.ExternalScheme);
    }

    public static OpenIdConnectEvents CreateGoogleEvents()
    {
        return new OpenIdConnectEvents
        {
            OnAccessDenied = async context =>
            {
                await HandleProviderFailureAsync(context.HttpContext, context.Properties, ExternalAuthConstants.CancelledError);
                context.HandleResponse();
            },
            OnRemoteFailure = async context =>
            {
                await HandleProviderFailureAsync(context.HttpContext, context.Properties, ExternalAuthConstants.FailedError);
                context.HandleResponse();
            }
        };
    }

    public static string BuildLoginErrorRedirectUrl(string errorCode)
    {
        return $"{AccountUrlHelper.Login}?{ExternalAuthConstants.ErrorQueryParameter}={errorCode}";
    }

    private static async Task HandleProviderFailureAsync(HttpContext context, AuthenticationProperties properties, string errorCode)
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";

        var transactionService = context.RequestServices.GetRequiredService<IAuthExternalTransactionService>();
        await ClearExternalAuthStateAsync(context, transactionService, properties);

        context.Response.Redirect(BuildLoginErrorRedirectUrl(errorCode));
    }

    private static bool IsProviderConfigured(string provider, IGoogleAuthOptions googleAuthOptions)
    {
        return provider == ExternalAuthConstants.GoogleProvider
            && !string.IsNullOrWhiteSpace(googleAuthOptions.ClientId)
            && !string.IsNullOrWhiteSpace(googleAuthOptions.ClientSecret);
    }
}
