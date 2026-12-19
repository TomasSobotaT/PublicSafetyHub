using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Tools;
using System.ComponentModel;
using FluentValidation;
using PublicSafetyHub.AI.AIModels.Email;
using PublicSafetyHub.AI.AIModels.Tools;
using PublicSafetyHub.AI.Tools.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Integration.Repositories.Interfaces;

namespace PublicSafetyHub.Application.Tools;

public class EmailTool(
    IEmailRepository emailRepository,
    IValidator<SendEmailRequest> sendEmailRequestValidator,
    IUserContext userContext,
    IEmailOptions emailOptions, IStringLocalizer<ToolsMessages> localizer) : IEmailTool
{
    public async Task<SendEmailResponse> SendEmailAsync(
        [Description("One recipient email address, without a display name, at most 254 characters.")] string to,
        [Description("Email subject, at most 200 characters, without line breaks.")] string subject,
        [Description("Plain-text email body, at most 5000 characters. Send the exact user-approved text.")] string body)
    {
        var userId = userContext.GetUserId();

        if (!userId.HasValue)
        {
            return new SendEmailResponse { Error = ResultHelper.Unauthorized(localizer["Email_LoginRequired"]) };
        }

        if (!userContext.IsAuthenticated())
        {
            return new SendEmailResponse { Error = ResultHelper.Forbidden(localizer["Email_ApiAccessRequired"]) };
        }

        if (!userContext.IsInAnyRole(UserRole.PowerUser, UserRole.Admin))
        {
            return new SendEmailResponse { Error = ResultHelper.Forbidden(localizer["Email_RoleRequired"]) };
        }

        var request = new SendEmailRequest { To = to, Subject = subject, Body = body };
        var validation = await sendEmailRequestValidator.ValidateAsync(request);

        if (!validation.IsValid)
        {
            return new SendEmailResponse { Error = ResultHelper.Validation(validation.Errors[0].ErrorMessage) };
        }

        if (!emailOptions.Smtp.Enabled)
        {
            return new SendEmailResponse { Error = ResultHelper.Unavailable(localizer["Email_SmtpDisabled"]) };
        }

        var status = await emailRepository.SendEmailAsync(to, subject, body);

        return new SendEmailResponse
        {
            Status = status,
            Error = status switch
            {
                EmailSendStatus.Accepted => null,
                EmailSendStatus.Unknown => ResultHelper.Unavailable(localizer["Email_OutcomeUnknown"]),
                _ => ResultHelper.Unavailable(localizer["Email_Rejected"]),
            },
        };
    }

    public IReadOnlyList<AgentToolFunction> GetFunctions()
    {
        return
        [
            new AgentToolFunction
            {
                Name = "SendEmail",
                Description = "Send a plain-text email only on the user's explicit sending instruction or consent to a specific draft. Use the exact recipient, subject (at most 200 characters), and body (at most 5000 characters). Requires authentication and the PowerUser or Admin role. Never retry an Unknown outcome automatically.",
                Handler = (Func<string, string, string, Task<SendEmailResponse>>)SendEmailAsync,
            },
        ];
    }
}
