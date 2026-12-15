using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Blazor.Components.Articles;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Host.BuilderExtensions;

internal static class InitialArticlePageRenderer
{
    private const string AppStart = "<div id=\"app\">";
    private const string AppEnd = "<!--app-end-->";
    private const string HtmlContentType = "text/html; charset=utf-8";

    public static async Task<IResult> RenderAsync(HttpContext context, string html)
    {
        var services = context.RequestServices;
        var loggerFactory = services.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger(nameof(InitialArticlePageRenderer));
        var start = html.IndexOf(AppStart, StringComparison.Ordinal);
        var end = html.IndexOf(AppEnd, StringComparison.Ordinal);

        if (start < 0 || end <= start)
        {
            logger.LogError("V šabloně index.html chybí vymezení obsahu Blazoru.");
            return Results.Content(html, HtmlContentType, statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        try
        {
            var service = services.GetRequiredService<IArticleService>();
            var result = await service.GetArticlesAsync(new FilteredRequest<ArticleFilter>
            {
                PageNumber = 1,
                PageSize = ArticleListUrlHelper.PageSize
            });

            if (!result.IsSuccess)
            {
                logger.LogWarning("První stránku článků se nepodařilo načíst.");
                return Results.Content(html, HtmlContentType, statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            var page = result.Value;
            await using var renderer = new HtmlRenderer(services, loggerFactory);
            var rendered = await renderer.Dispatcher.InvokeAsync(async () =>
            {
                var parameters = ParameterView.FromDictionary(new Dictionary<string, object>
                {
                    [nameof(InitialArticleList.Articles)] = page.Items
                });
                var component = await renderer.RenderComponentAsync<InitialArticleList>(parameters);
                return component.ToHtmlString();
            });

            var content = $"{AppStart}{rendered}</div>";

            return Results.Content(html[..start] + content + html[(end + AppEnd.Length)..], HtmlContentType);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "První výpis článků se nepodařilo vykreslit.");
            return Results.Content(html, HtmlContentType, statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
