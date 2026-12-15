using FluentValidation;
using PublicSafetyHub.Core.Helpers;
using PublicSafetyHub.Models.Documents;

namespace PublicSafetyHub.Application.Validators;

public class DocumentValidator : AbstractValidator<Document>
{
    public DocumentValidator()
    {
        RuleFor(document => document.Title).NotEmpty().MaximumLength(512);
        RuleFor(document => document.Body).NotEmpty();
        RuleFor(document => document.Url).MaximumLength(2048)
            .Must(url => string.IsNullOrWhiteSpace(url) ||
                (UrlHelper.TryCreateHttpUri(url, out var uri) &&
                !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrWhiteSpace(uri.UserInfo)))
            .WithMessage("Url must be an absolute HTTP or HTTPS URL without credentials.");
    }
}
