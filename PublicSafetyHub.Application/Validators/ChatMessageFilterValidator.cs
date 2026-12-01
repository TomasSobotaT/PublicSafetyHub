using FluentValidation;
using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Application.Validators;

public class ChatMessageFilterValidator : AbstractValidator<ChatMessageFilter>
{
    public ChatMessageFilterValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(filter => filter.BeforeSequence)
            .GreaterThan(0).WithMessage("BeforeSequence must be greater than zero.");

        RuleFor(filter => filter.AfterSequence)
            .GreaterThanOrEqualTo(0).WithMessage("AfterSequence must not be negative.");

        RuleFor(filter => filter)
            .Must(filter => !filter.BeforeSequence.HasValue || !filter.AfterSequence.HasValue)
            .WithMessage("BeforeSequence and AfterSequence cannot be combined.");
    }
}
