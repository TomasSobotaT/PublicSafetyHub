using FluentValidation;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Auth;
using PublicSafetyHub.Models.Auth.Requests;

namespace PublicSafetyHub.Application.Validators;

public class RegisterUserRequestValidator : AbstractValidator<RegisterUserRequest>
{
    public RegisterUserRequestValidator(IStringLocalizer<AuthMessages> localizer)
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(registerUserRequest => registerUserRequest.Email)
            .NotEmpty().WithMessage(_ => localizer["Register_EmailRequired"])
            .MaximumLength(256).WithMessage(_ => localizer["Register_EmailMaxLength"])
            .EmailAddress().WithMessage(_ => localizer["Register_EmailInvalid"]);

        RuleFor(registerUserRequest => registerUserRequest.Password)
            .NotEmpty().WithMessage(_ => localizer["Register_PasswordRequired"])
            .MinimumLength(12).WithMessage(_ => localizer["Register_PasswordMinLength"])
            .MaximumLength(128).WithMessage(_ => localizer["Register_PasswordMaxLength"]);

        RuleFor(registerUserRequest => registerUserRequest.ConfirmPassword)
            .NotEmpty().WithMessage(_ => localizer["Register_ConfirmPasswordRequired"])
            .MaximumLength(128).WithMessage(_ => localizer["Register_ConfirmPasswordMaxLength"])
            .Equal(registerUserRequest => registerUserRequest.Password, StringComparer.Ordinal).WithMessage(_ => localizer["Register_PasswordsMustMatch"]);
    }
}
