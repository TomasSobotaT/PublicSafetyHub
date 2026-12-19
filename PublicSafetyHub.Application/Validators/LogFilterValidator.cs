using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Validation;
using FluentValidation;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Models.Logging;

namespace PublicSafetyHub.Application.Validators;

public class LogFilterValidator : AbstractValidator<LogFilter>
{
    public LogFilterValidator(IStringLocalizer<ValidationMessages> localizer)
    {
        RuleForEach(filter => filter.Levels)
            .NotEmpty().WithMessage(_ => localizer["Common_Required"])
            .IsEnumName(typeof(LogSeverity), caseSensitive: false)
            .WithMessage(_ => localizer["Common_UnsupportedValue"]);
        RuleFor(filter => filter.DateFrom).Must(value => !value.HasValue || value.Value.Kind == DateTimeKind.Utc)
            .WithMessage(_ => localizer["Logs_DateFromUtc"]);
        RuleFor(filter => filter.DateTo).Must(value => !value.HasValue || value.Value.Kind == DateTimeKind.Utc)
            .WithMessage(_ => localizer["Logs_DateToUtc"]);
        RuleFor(filter => filter).Must(filter => !filter.DateFrom.HasValue || !filter.DateTo.HasValue || filter.DateFrom.Value <= filter.DateTo.Value)
            .WithMessage(_ => localizer["Logs_DateOrder"]);
        RuleFor(filter => filter.Category).MaximumLength(512).WithMessage(_ => localizer["Common_MaxLength"]);
        RuleFor(filter => filter.SearchValue).MaximumLength(2048).WithMessage(_ => localizer["Common_MaxLength"]);
        RuleFor(filter => filter.TraceId).MaximumLength(128).WithMessage(_ => localizer["Common_MaxLength"]);
    }
}
