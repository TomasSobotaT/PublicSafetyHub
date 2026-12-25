using Microsoft.AspNetCore.Authentication;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Base.Results;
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

    private static bool IsProviderConfigured(string provider, IGoogleAuthOptions googleAuthOptions)
    {
        return provider == ExternalAuthConstants.GoogleProvider
            && !string.IsNullOrWhiteSpace(googleAuthOptions.ClientId)
            && !string.IsNullOrWhiteSpace(googleAuthOptions.ClientSecret);
    }
}
