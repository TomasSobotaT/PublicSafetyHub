using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Auth;
using FluentValidation;
using PublicSafetyHub.Models.Auth.Requests;

namespace PublicSafetyHub.Application.Validators;

public class ResendEmailConfirmationRequestValidator : AbstractValidator<ResendEmailConfirmationRequest>
{
    public ResendEmailConfirmationRequestValidator(IStringLocalizer<AuthMessages> localizer)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.Email)
            .NotEmpty().WithMessage(_ => localizer["Register_EmailRequired"])
            .MaximumLength(256).WithMessage(_ => localizer["Register_EmailMaxLength"])
            .EmailAddress().WithMessage(_ => localizer["Register_EmailInvalid"]);
    }
}
