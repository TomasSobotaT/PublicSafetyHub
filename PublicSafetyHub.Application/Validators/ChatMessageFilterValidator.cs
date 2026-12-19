using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Validation;
using FluentValidation;
using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Application.Validators;

public class ChatMessageFilterValidator : AbstractValidator<ChatMessageFilter>
{
    public ChatMessageFilterValidator(IStringLocalizer<ValidationMessages> localizer)
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(filter => filter.BeforeSequence)
            .GreaterThan(0).WithMessage(_ => localizer["Chat_BeforeSequence"]);

        RuleFor(filter => filter.AfterSequence)
            .GreaterThanOrEqualTo(0).WithMessage(_ => localizer["Chat_AfterSequence"]);

        RuleFor(filter => filter)
            .Must(filter => !filter.BeforeSequence.HasValue || !filter.AfterSequence.HasValue)
            .WithMessage(_ => localizer["Chat_SequenceConflict"]);
    }
}
