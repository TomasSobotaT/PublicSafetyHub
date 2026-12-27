using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Auth;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Integration.Repositories.Interfaces;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Application.Services;

public class EmailService(
    UserManager<UserEntity> userManager,
    IAuthOptions authOptions,
    IEmailRepository emailRepository,
    ILogger<EmailService> logger, IStringLocalizer<AuthMessages> localizer)
    : IEmailService
{
    public async Task<ApplicationResult<NoValueResult>> SendEmailConfirmationAsync(UserEntity user)
    {
        var confirmationUrl = await CreateEmailConfirmationUrlAsync(user);
        const string message = "Potvrďte svou e-mailovou adresu pro účet na webu Státní složky.";
        return await SendConfirmationAsync(user.Email, confirmationUrl, message, user.Id);
    }

    public async Task<ApplicationResult<NoValueResult>> SendExternalRegistrationConfirmationAsync(string email, string confirmationCode)
    {
        if (string.IsNullOrWhiteSpace(confirmationCode))
        {
            return ResultHelper.Validation(localizer["Email_InvalidConfirmationLink"]);
        }

        var endpoint = new Uri(new Uri(authOptions.Issuer), "/api/v1/auth/external/confirm-email");
        var confirmationUrl = QueryHelpers.AddQueryString(endpoint.AbsoluteUri, "confirmationCode", confirmationCode);
        const string message = "Pro dokončení registrace na webu Státní složky otevřete odkaz ve stejném prohlížeči, ve kterém jste registraci zahájili, a potvrďte svůj e-mail.";

        return await SendConfirmationAsync(email, confirmationUrl, message);
    }

    private async Task<ApplicationResult<NoValueResult>> SendConfirmationAsync(string email, string confirmationUrl, string message, int? userId = null)
    {
        const string subject = "Potvrďte svůj e-mail | Státní složky";
        var textBody = $"{message}\n{confirmationUrl}\n\nPokud jste se neregistrovali, zprávu můžete ignorovat.";
        var htmlBody = CreateEmailConfirmationHtml(confirmationUrl, message);

        var sendStatus = await emailRepository.SendEmailAsync(email, subject, textBody, htmlBody);

        if (sendStatus == EmailSendStatus.Accepted)
        {
            logger.LogInformation("SMTP accepted the confirmation email. User ID: {UserId}.", userId);
            return NoValueResult.Value;
        }

        logger.LogWarning("Confirmation email could not be confirmed by SMTP. User ID: {UserId}. Status: {Status}.", userId, sendStatus);

        return ResultHelper.Unavailable(localizer["Email_SendUnverified"], EmailConfirmationStatus.SendFailedErrorCode);
    }

    private async Task<string> CreateEmailConfirmationUrlAsync(UserEntity user)
    {
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        var confirmationCode = WebEncoders.Base64UrlEncode(tokenBytes);

        var queryParameters = new Dictionary<string, string>
        {
            ["userId"] = user.Id.ToString(CultureInfo.InvariantCulture),
            ["confirmationCode"] = confirmationCode
        };

        var confirmationEndpoint = new Uri(new Uri(authOptions.Issuer), "/api/v1/auth/confirm-email");
        return QueryHelpers.AddQueryString(confirmationEndpoint.AbsoluteUri, queryParameters);
    }

    private static string CreateEmailConfirmationHtml(string confirmationUrl, string message)
    {
        var escapedUrl = HtmlEncoder.Default.Encode(confirmationUrl);

        return $"""
            <!doctype html>
            <html lang="cs">
            <body style="margin:0;padding:24px;background:#f6f7fa;color:#071534;font-family:Arial,sans-serif">
              <div style="max-width:520px;margin:0 auto;background:#fff;border:1px solid #d2dbe8;border-radius:8px">
                <div style="background:#0062b5;color:#fff;padding:16px 24px;font-size:20px;font-weight:bold">Státní složky</div>
                <div style="padding:24px">
                  <h1 style="margin:0 0 16px;font-size:24px">Potvrzení e-mailu</h1>
                  <p>{HtmlEncoder.Default.Encode(message)}</p>
                  <p style="margin:24px 0"><a href="{escapedUrl}" style="display:inline-block;background:#0062b5;color:#fff;padding:12px 20px;border-radius:6px;text-decoration:none;font-weight:bold">Potvrdit e-mail</a></p>
                  <p>Pokud jste se neregistrovali, zprávu můžete ignorovat.</p>
                </div>
              </div>
            </body>
            </html>
            """;
    }
}
