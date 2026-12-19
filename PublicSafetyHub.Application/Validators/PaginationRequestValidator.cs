using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Validation;
using FluentValidation;
using PublicSafetyHub.Base.Filtering;

namespace PublicSafetyHub.Application.Validators;

public class PaginationRequestValidator : AbstractValidator<PaginationRequest>
{
    public PaginationRequestValidator(IStringLocalizer<ValidationMessages> localizer)
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage(_ => localizer["Pagination_PageNumber"]);

        RuleFor(request => request.PageSize)
            .InclusiveBetween(1, 100).WithMessage(_ => localizer["Pagination_PageSize"]);

        RuleFor(request => request.PageNumber)
            .Must((request, pageNumber) => ((long)pageNumber - 1) * request.PageSize <= int.MaxValue)
            .WithMessage(_ => localizer["Pagination_Offset"]);
    }
}
