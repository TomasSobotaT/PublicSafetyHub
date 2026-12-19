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
        const string subject = "Potvrďte svůj e-mail | Státní složky";
        var confirmationUrl = await CreateEmailConfirmationUrlAsync(user);
        var textBody = $"Potvrďte svou e-mailovou adresu pro účet na webu Státní složky:\n{confirmationUrl}\n\nPokud jste se neregistrovali, zprávu můžete ignorovat.";
        var htmlBody = CreateEmailConfirmationHtml(confirmationUrl);

        var sendStatus = await emailRepository.SendEmailAsync(user.Email, subject, textBody, htmlBody);

        if (sendStatus == EmailSendStatus.Accepted)
        {
            logger.LogInformation("SMTP accepted the confirmation email for user {UserId}.", user.Id);
            return NoValueResult.Value;
        }

        logger.LogWarning("Confirmation email for user {UserId} could not be confirmed by SMTP. Status: {Status}.", user.Id, sendStatus);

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

    private static string CreateEmailConfirmationHtml(string confirmationUrl)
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
                  <p>Potvrďte svou e-mailovou adresu pro účet na webu Státní složky.</p>
                  <p style="margin:24px 0"><a href="{escapedUrl}" style="display:inline-block;background:#0062b5;color:#fff;padding:12px 20px;border-radius:6px;text-decoration:none;font-weight:bold">Potvrdit e-mail</a></p>
                  <p>Pokud jste se neregistrovali, zprávu můžete ignorovat.</p>
                </div>
              </div>
            </body>
            </html>
            """;
    }
}
