using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Auth;
using FluentValidation;
using PublicSafetyHub.Models.Auth.Requests;

namespace PublicSafetyHub.Application.Validators;

public class DeleteUserRequestValidator : AbstractValidator<DeleteUserRequest>
{
    public DeleteUserRequestValidator(IStringLocalizer<AuthMessages> localizer)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(deleteUserRequest => deleteUserRequest.Password)
            .NotEmpty().WithMessage(_ => localizer["Register_PasswordRequired"])
            .MaximumLength(128).WithMessage(_ => localizer["Register_PasswordMaxLength"]);
    }
}
