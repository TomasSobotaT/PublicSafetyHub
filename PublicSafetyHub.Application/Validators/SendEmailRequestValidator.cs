using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Validation;
using System.Net.Mail;
using FluentValidation;
using PublicSafetyHub.AI.AIModels.Email;
using PublicSafetyHub.Core.Constants;

namespace PublicSafetyHub.Application.Validators;

public class SendEmailRequestValidator : AbstractValidator<SendEmailRequest>
{
    public SendEmailRequestValidator(IStringLocalizer<ValidationMessages> localizer)
    {
        RuleFor(request => request.To)
            .NotEmpty().WithMessage(_ => localizer["Common_Required"])
            .MaximumLength(EmailConstants.MaxAddressLength).WithMessage(_ => localizer["Common_MaxLength"])
            .Must(IsSingleAddress)
            .WithMessage(_ => localizer["Email_Recipient"]);

        RuleFor(request => request.Subject)
            .NotEmpty().WithMessage(_ => localizer["Common_Required"])
            .MaximumLength(EmailConstants.MaxSubjectLength).WithMessage(_ => localizer["Common_MaxLength"])
            .Must(subject => !string.IsNullOrWhiteSpace(subject))
            .WithMessage(_ => localizer["Email_Subject"]);
    }

    private static bool IsSingleAddress(string email)
    {
        return !string.IsNullOrWhiteSpace(email) && MailAddress.TryCreate(email, out var emailAddress) && string.Equals(emailAddress.Address, email, StringComparison.Ordinal);
    }
}
