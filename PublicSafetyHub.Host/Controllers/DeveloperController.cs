using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Host.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/developer")]
[Authorize(Roles = "Admin")]
public class DeveloperController(
    IArmyArticleImportService armyArticleImportService,
    IPoliceArticleImportService policeArticleImportService,
    IFirefightersArticleImportService firefightersArticleImportService)
    : ControllerBase
{
    [HttpPost("articles/import")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task ImportArticlesAsync()
    {
        await armyArticleImportService.ImportAsync();
        await policeArticleImportService.ImportAsync();
        await firefightersArticleImportService.ImportAsync();
    }

    [HttpPost("articles/main")]
    [ProducesResponseType<MainArticle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> SelectAndSaveMainArticleAsync(
        [FromQuery, BindRequired] int hoursBack,
        [FromServices] IMainArticleService mainArticleService)
    {
        var result = await mainArticleService.SelectAndSaveMainArticleAsync(hoursBack);
        return result.ToActionResult();
    }
}
