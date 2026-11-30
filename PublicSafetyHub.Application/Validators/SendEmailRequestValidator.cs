using System.Net.Mail;
using FluentValidation;
using PublicSafetyHub.AI.AIModels.Email;
using PublicSafetyHub.Core.Constants;

namespace PublicSafetyHub.Application.Validators;

public class SendEmailRequestValidator : AbstractValidator<SendEmailRequest>
{
    public SendEmailRequestValidator()
    {
        RuleFor(request => request.To)
            .NotEmpty()
            .MaximumLength(EmailConstants.MaxAddressLength)
            .Must(IsSingleAddress)
            .WithMessage("To must be a single valid email address without a display name.");

        RuleFor(request => request.Subject)
            .NotEmpty()
            .MaximumLength(EmailConstants.MaxSubjectLength)
            .Must(subject => !string.IsNullOrWhiteSpace(subject))
            .WithMessage("Subject must not contain line breaks or null characters.");
    }

    private static bool IsSingleAddress(string email)
    {
        return !string.IsNullOrWhiteSpace(email) && MailAddress.TryCreate(email, out var emailAddress) && string.Equals(emailAddress.Address, email, StringComparison.Ordinal);
    }
}
