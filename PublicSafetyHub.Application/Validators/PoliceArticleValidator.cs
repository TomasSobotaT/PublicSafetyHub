using FluentValidation;
using PublicSafetyHub.Core.Helpers;
using PublicSafetyHub.Integration.IntegrationModels;

namespace PublicSafetyHub.Application.Validators;

public class PoliceArticleValidator : AbstractValidator<PoliceArticle>
{
    public PoliceArticleValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(article => article.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(400).WithMessage("Title must not exceed 400 characters.");

        RuleFor(article => article.Content)
            .NotEmpty().WithMessage("Content is required.");

        RuleFor(article => article.OriginUrl)
            .NotEmpty().WithMessage("OriginUrl is required.")
            .MaximumLength(2048).WithMessage("OriginUrl must not exceed 2048 characters.")
            .Must(UrlHelper.IsAbsoluteUrl)
            .WithMessage("OriginUrl must be an absolute URL.");

        RuleFor(article => article.PublishedAt)
            .NotNull().WithMessage("PublishedAt is required to determine the import period.");
    }
}
