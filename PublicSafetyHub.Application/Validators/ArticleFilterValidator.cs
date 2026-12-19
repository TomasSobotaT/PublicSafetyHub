using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Validation;
using FluentValidation;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Application.Validators;

public class ArticleFilterValidator : AbstractValidator<ArticleFilter>
{
    public ArticleFilterValidator(IStringLocalizer<ValidationMessages> localizer)
    {
        RuleFor(filter => filter.Type)
            .IsEnumName(typeof(ArticleType), caseSensitive: false)
            .WithMessage(_ => localizer["Common_UnsupportedValue"])
            .When(filter => !string.IsNullOrWhiteSpace(filter.Type));
        RuleFor(filter => filter.SearchMode)
            .IsEnumName(typeof(SearchMode), caseSensitive: false)
            .WithMessage(_ => localizer["Common_UnsupportedValue"])
            .When(filter => !string.IsNullOrWhiteSpace(filter.SearchMode));
        RuleFor(filter => filter)
            .Must(filter => !filter.PublishedFrom.HasValue || !filter.PublishedTo.HasValue || filter.PublishedFrom.Value <= filter.PublishedTo.Value)
            .WithMessage(_ => localizer["Articles_DateOrder"]);
    }
}
