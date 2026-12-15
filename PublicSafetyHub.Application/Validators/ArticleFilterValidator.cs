using FluentValidation;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Application.Validators;

public class ArticleFilterValidator : AbstractValidator<ArticleFilter>
{
    public ArticleFilterValidator()
    {
        RuleFor(filter => filter.Type)
            .IsEnumName(typeof(ArticleType), caseSensitive: false)
            .When(filter => !string.IsNullOrWhiteSpace(filter.Type));
        RuleFor(filter => filter.SearchMode)
            .IsEnumName(typeof(SearchMode), caseSensitive: false)
            .When(filter => !string.IsNullOrWhiteSpace(filter.SearchMode));
        RuleFor(filter => filter)
            .Must(filter => !filter.PublishedFrom.HasValue || !filter.PublishedTo.HasValue || filter.PublishedFrom.Value <= filter.PublishedTo.Value)
            .WithMessage("PublishedFrom must not be later than PublishedTo.");
    }
}
