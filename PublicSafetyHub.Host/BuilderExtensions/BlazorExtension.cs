using System.Globalization;
using System.Resources;
using System.Text.Encodings.Web;
using System.Text.Json;
using PublicSafetyHub.Core.Helpers;
using PublicSafetyHub.Localization.Client.Articles;
using PublicSafetyHub.Models.Web;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class BlazorExtension
{
    private const string SiteName = "Státní složky";
    private const string SiteDescription = "Procházejte zprávy Policie ČR, hasičů a Armády ČR na jednom místě. Hledejte podle slov i významu a otevřete si původní zprávu přímo u zdroje.";
    private static readonly ResourceManager ArticleMessages = new(typeof(ArticlesMessages));

    extension(WebApplication app)
    {
        public void MapBlazor()
        {
            var origin = GetPublicOrigin(app.Configuration["Seo:PublicOrigin"]);
            var sharingMetadata = ArticleRoute.Options.ToDictionary(category => category, category => CreateSharingMetadata(origin, category));
            var websiteMetadata = CreateWebsiteStructuredData(origin);

            foreach (var serverPath in new[] { "/api", "/connect", "/.well-known", "/_framework", "/_content", "/openapi", "/swagger", "/assets", "/css", "/js", "/images" })
            {
                app.MapFallback(serverPath + "/{**path}", () => Results.NotFound());
            }

            string[] pageMethods = [HttpMethods.Get, HttpMethods.Head];
            Func<HttpContext, Task<IResult>> renderKnownPage = context => RenderPageAsync(context, StatusCodes.Status200OK);
            Func<HttpContext, Task<IResult>> renderMissingPage = context => RenderPageAsync(context, StatusCodes.Status404NotFound);

            foreach (var route in AccountUrlHelper.Routes.Prepend(ArticleRoute.Home))
            {
                app.MapMethods(route, pageMethods, renderKnownPage)
                    .ExcludeFromDescription();
            }

            app.MapFallback("{*path:nonfile}", renderMissingPage)
                .WithMetadata(new HttpMethodMetadata(pageMethods))
                .ExcludeFromDescription();

            async Task<IResult> RenderPageAsync(HttpContext context, int statusCode)
            {
                if (IsAccountPage(context.Request.Path))
                {
                    context.Response.Headers.CacheControl = "no-store";
                    context.Response.Headers["Referrer-Policy"] = "same-origin";
                }

                var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");

                if (!index.Exists)
                {
                    return Results.NotFound();
                }

                using var reader = new StreamReader(index.CreateReadStream());
                var html = await reader.ReadToEndAsync();

                if (statusCode == StatusCodes.Status200OK)
                {
                    var isArticleList = context.Request.Path == ArticleRoute.Home;
                    var slug = isArticleList ? context.Request.Query[ArticleRoute.CategoryParameterName].FirstOrDefault() : null;
                    var category = ArticleRoute.Options.FirstOrDefault(x => string.Equals(x.Slug, slug, StringComparison.OrdinalIgnoreCase)) ?? ArticleRoute.All;

                    if (isArticleList)
                    {
                        html = SetArticleListTitle(html, category);
                    }

                    var canonicalUrl = GetCanonicalUrl(context.Request, origin, category);
                    var metadata = sharingMetadata[category];

                    if (canonicalUrl == origin)
                    {
                        metadata += Environment.NewLine + websiteMetadata;
                    }

                    if (canonicalUrl is not null)
                    {
                        var href = HtmlEncoder.Default.Encode(canonicalUrl.AbsoluteUri);
                        metadata += Environment.NewLine + $"""    <link rel="canonical" href="{href}" />""";
                    }
                    else if (IsSearchPage(context.Request) || IsAccountPage(context.Request.Path))
                    {
                        metadata += Environment.NewLine + """    <meta name="robots" content="noindex" />""";
                    }

                    html = html.Replace("</head>", $"{metadata}{Environment.NewLine}</head>", StringComparison.Ordinal);
                }

                return Results.Content(html, "text/html; charset=utf-8", statusCode: statusCode);
            }
        }
    }

    private static string SetArticleListTitle(string html, ArticleRoute category)
    {
        var title = HtmlEncoder.Default.Encode(ArticleMessages.GetString(category.TitleKey, CultureInfo.GetCultureInfo("cs-CZ")));
        var englishTitle = HtmlEncoder.Default.Encode(ArticleMessages.GetString(category.TitleKey, CultureInfo.GetCultureInfo("en-GB")));
        var start = html.IndexOf("<title", StringComparison.Ordinal);
        var end = html.IndexOf("</title>", StringComparison.Ordinal);

        return start >= 0 && end > start
            ? $"""{html[..start]}<title data-startup-en="{englishTitle}">{title}{html[end..]}"""
            : html;
    }

    private static bool IsSearchPage(HttpRequest request)
    {
        return request.Path == ArticleRoute.Home && !string.IsNullOrWhiteSpace(request.Query[ArticleRoute.SearchParameterName]);
    }

    private static bool IsAccountPage(PathString requestPath)
    {
        var path = requestPath.Value?.TrimEnd('/');

        return AccountUrlHelper.Routes.Contains(path, StringComparer.OrdinalIgnoreCase);
    }

    private static Uri GetCanonicalUrl(HttpRequest request, Uri origin, ArticleRoute selectedCategory)
    {
        if (request.Path != ArticleRoute.Home || IsSearchPage(request))
        {
            return null;
        }

        var category = request.Query[ArticleRoute.CategoryParameterName];

        if (category.Count == 0 || (category.Count == 1 && string.IsNullOrWhiteSpace(category[0])))
        {
            return origin;
        }

        if (category.Count != 1)
        {
            return null;
        }

        return selectedCategory.Slug is null ? null : new Uri(origin, selectedCategory.Href);
    }

    private static Uri GetPublicOrigin(string publicOrigin)
    {
        if (!UrlHelper.TryCreateHttpsOriginUri(publicOrigin, out var origin))
        {
            throw new InvalidOperationException("Seo:PublicOrigin musí obsahovat absolutní HTTPS adresu webu bez cesty, parametrů a přihlašovacích údajů.");
        }

        return origin;
    }

    private static string CreateSharingMetadata(Uri origin, ArticleRoute category)
    {
        var title = HtmlEncoder.Default.Encode(ArticleMessages.GetString(category.TitleKey, CultureInfo.GetCultureInfo("cs-CZ")));
        var description = category.Slug switch
        {
            ArticleRoute.Police => "Aktuální zprávy Policie ČR o dopravních nehodách, pátrání, vyšetřování trestných činů a prevenci kriminality.",
            ArticleRoute.Firefighters => "Aktuální zprávy hasičů o požárech, záchranných akcích, dopravních nehodách a zásazích při živelních pohromách.",
            ArticleRoute.Army => "Aktuální zprávy Armády ČR o výcviku vojáků, vojenských cvičeních, zahraničních misích a armádní technice.",
            _ => SiteDescription
        };
        const string imageAlt = "Logo a nápis Státní složky nad modrým panoramatem Prahy.";
        var pageUrl = HtmlEncoder.Default.Encode(new Uri(origin, category.Href).AbsoluteUri);
        var imageUrl = HtmlEncoder.Default.Encode(new Uri(origin, "/images/og-default.jpg").AbsoluteUri);

        return $"""
                <meta name="description" content="{description}" />
                <meta property="og:type" content="website" />
                <meta property="og:locale" content="cs_CZ" />
                <meta property="og:site_name" content="{SiteName}" />
                <meta property="og:title" content="{title}" />
                <meta property="og:description" content="{description}" />
                <meta property="og:url" content="{pageUrl}" />
                <meta property="og:image" content="{imageUrl}" />
                <meta property="og:image:type" content="image/jpeg" />
                <meta property="og:image:width" content="1200" />
                <meta property="og:image:height" content="630" />
                <meta property="og:image:alt" content="{imageAlt}" />
                <meta name="twitter:card" content="summary_large_image" />
                <meta name="twitter:title" content="{title}" />
                <meta name="twitter:description" content="{description}" />
                <meta name="twitter:image" content="{imageUrl}" />
                <meta name="twitter:image:alt" content="{imageAlt}" />
            """;
    }

    private static string CreateWebsiteStructuredData(Uri origin)
    {
        var website = new Dictionary<string, object>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "WebSite",
            ["@id"] = new Uri(origin, "#website").AbsoluteUri,
            ["url"] = origin.AbsoluteUri,
            ["name"] = SiteName,
            ["description"] = SiteDescription,
            ["inLanguage"] = new[] { "cs-CZ", "en-GB" }
        };

        var json = JsonSerializer.Serialize(website);
        return $"""    <script type="application/ld+json">{json}</script>""";
    }
}
