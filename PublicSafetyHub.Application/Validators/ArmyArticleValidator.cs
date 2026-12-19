using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Validation;
using FluentValidation;
using PublicSafetyHub.Core.Helpers;
using PublicSafetyHub.Integration.IntegrationModels;

namespace PublicSafetyHub.Application.Validators;

public class ArmyArticleValidator : AbstractValidator<ArmyArticle>
{
    public ArmyArticleValidator(IStringLocalizer<ValidationMessages> localizer)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(article => article.Title)
            .NotEmpty().WithMessage(_ => localizer["Import_TitleRequired"])
            .MaximumLength(400).WithMessage(_ => localizer["Import_TitleLength"]);

        RuleFor(article => article.Description)
            .NotEmpty().WithMessage(_ => localizer["Import_DescriptionRequired"]);

        RuleFor(article => article.OriginUrl)
            .NotEmpty().WithMessage(_ => localizer["Import_OriginUrlRequired"])
            .MaximumLength(2048).WithMessage(_ => localizer["Import_OriginUrlLength"])
            .Must(UrlHelper.IsAbsoluteUrl)
            .WithMessage(_ => localizer["Import_OriginUrlInvalid"]);
    }
}
