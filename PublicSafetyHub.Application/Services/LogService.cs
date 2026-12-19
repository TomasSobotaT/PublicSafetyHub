using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Api;
using AutoMapper;
using FluentValidation;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.Projections;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Core.Specifications;
using PublicSafetyHub.Models.Logging;
using PublicSafetyHub.Base.Filtering;

namespace PublicSafetyHub.Application.Services;

public class LogService(
    ILogRepository logRepository,
    IMapper mapper,
    IValidator<PaginationRequest> paginationRequestValidator,
    IValidator<LogFilter> logFilterValidator, IStringLocalizer<ApiMessages> localizer) : ILogService
{
    public async Task<ApplicationResult<PagedResult<Log>>> GetLogsAsync(FilteredRequest<LogFilter> request)
    {
        var paginationValidation = await paginationRequestValidator.ValidateAsync(request);

        if (!paginationValidation.IsValid)
        {
            return ResultHelper.Validation(paginationValidation.Errors[0].ErrorMessage);
        }

        if (request.Filter is not null)
        {
            var filterValidation = await logFilterValidator.ValidateAsync(request.Filter);

            if (!filterValidation.IsValid)
            {
                return ResultHelper.Validation(filterValidation.Errors[0].ErrorMessage);
            }
        }

        var specification = request.Filter is null ? new LogSpecification() : mapper.Map<LogSpecification>(request.Filter);

        return await logRepository.GetPagedAsync(specification, request, projection: LogProjection.Log);
    }

    public async Task<ApplicationResult<PagedResult<string>>> GetCategoriesAsync(FilteredRequest<LogCategoryFilter> request)
    {
        var validation = await paginationRequestValidator.ValidateAsync(request);

        if (!validation.IsValid)
        {
            return ResultHelper.Validation(validation.Errors[0].ErrorMessage);
        }

        if (request.Filter?.SearchValue?.Length > 512)
        {
            return ResultHelper.Validation(localizer["Logs_SearchTooLong"]);
        }

        return await logRepository.GetCategoriesAsync(request.Filter?.SearchValue, request);
    }

    public async Task<ApplicationResult<Log>> GetLogAsync(Guid id)
    {
        var logEntity = await logRepository.GetAsync(id);
        return logEntity is null
            ? ResultHelper.NotFound(localizer["Logs_NotFound"])
            : mapper.Map<Log>(logEntity);
    }
}
