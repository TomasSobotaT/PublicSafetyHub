using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Validation;
using FluentValidation;
using PublicSafetyHub.Core.Helpers;
using PublicSafetyHub.Models.Documents;

namespace PublicSafetyHub.Application.Validators;

public class DocumentValidator : AbstractValidator<Document>
{
    public DocumentValidator(IStringLocalizer<ValidationMessages> localizer)
    {
        RuleFor(document => document.Title).NotEmpty().WithMessage(_ => localizer["Common_Required"]).MaximumLength(512).WithMessage(_ => localizer["Common_MaxLength"]);
        RuleFor(document => document.Body).NotEmpty().WithMessage(_ => localizer["Common_Required"]);
        RuleFor(document => document.Url).MaximumLength(2048).WithMessage(_ => localizer["Common_MaxLength"])
            .Must(url => string.IsNullOrWhiteSpace(url) ||
                (UrlHelper.TryCreateHttpUri(url, out var uri) &&
                !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrWhiteSpace(uri.UserInfo)))
            .WithMessage(_ => localizer["Documents_Url"]);
    }
}
