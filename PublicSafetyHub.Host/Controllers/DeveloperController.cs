using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicSafetyHub.Application.Services.Interfaces;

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
}
