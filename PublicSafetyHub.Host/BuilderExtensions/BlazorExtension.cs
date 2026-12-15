using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using PublicSafetyHub.Blazor.Helpers;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class BlazorExtension
{
    private const string SiteName = "Státní složky";

    extension(WebApplication app)
    {
        public void MapBlazor()
        {
            var origin = GetPublicOrigin(app.Configuration["Seo:PublicOrigin"]);
            var sharingMetadata = CreateSharingMetadata(origin);
            var homeMetadata = sharingMetadata + Environment.NewLine + CreateWebsiteStructuredData(origin);

            foreach (var serverPath in new[] { "/api", "/connect", "/.well-known", "/_framework", "/_content", "/openapi", "/swagger", "/assets", "/css", "/js", "/images" })
            {
                app.MapFallback(serverPath + "/{**path}", () => Results.NotFound());
            }

            string[] pageMethods = [HttpMethods.Get, HttpMethods.Head];
            Func<HttpContext, Task<IResult>> renderKnownPage = context => RenderPageAsync(context, StatusCodes.Status200OK);
            Func<HttpContext, Task<IResult>> renderMissingPage = context => RenderPageAsync(context, StatusCodes.Status404NotFound);

            var clientRoutes = typeof(Blazor.App).Assembly.ExportedTypes
                .Where(type => typeof(IComponent).IsAssignableFrom(type))
                .SelectMany(type => type.GetCustomAttributes<RouteAttribute>(inherit: false));

            foreach (var route in clientRoutes)
            {
                app.MapMethods(route.Template, pageMethods, renderKnownPage)
                    .ExcludeFromDescription();
            }

            app.MapFallback("{*path:nonfile}", renderMissingPage)
                .WithMetadata(new HttpMethodMetadata(pageMethods))
                .ExcludeFromDescription();

            async Task<IResult> RenderPageAsync(HttpContext context, int statusCode)
            {
                var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");

                if (!index.Exists)
                {
                    return Results.NotFound();
                }

                using var reader = new StreamReader(index.CreateReadStream());
                var html = await reader.ReadToEndAsync();

                if (statusCode == StatusCodes.Status200OK)
                {
                    var canonicalUrl = GetCanonicalUrl(context.Request, origin);
                    var metadata = canonicalUrl == origin ? homeMetadata : sharingMetadata;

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

                    if (context.Request.Path == "/" && !context.Request.QueryString.HasValue && HttpMethods.IsGet(context.Request.Method))
                    {
                        return await InitialArticlePageRenderer.RenderAsync(context, html);
                    }
                }

                return Results.Content(html, "text/html; charset=utf-8", statusCode: statusCode);
            }
        }
    }

    private static bool IsSearchPage(HttpRequest request)
    {
        return request.Path == "/" && !string.IsNullOrWhiteSpace(request.Query[ArticleListUrlHelper.SearchParameterName]);
    }

    private static bool IsAccountPage(PathString requestPath)
    {
        var path = requestPath.Value?.TrimEnd('/');

        return string.Equals(path, "/prihlaseni", StringComparison.OrdinalIgnoreCase)
            || string.Equals(path, "/registrace", StringComparison.OrdinalIgnoreCase)
            || string.Equals(path, "/authentication/login-callback", StringComparison.OrdinalIgnoreCase);
    }

    private static Uri GetCanonicalUrl(HttpRequest request, Uri origin)
    {
        if (request.Path != "/" || IsSearchPage(request))
        {
            return null;
        }

        var category = request.Query["kategorie"];
        if (category.Count == 0 || (category.Count == 1 && string.IsNullOrEmpty(category[0])))
        {
            return origin;
        }

        if (category.Count != 1)
        {
            return null;
        }

        return category[0]?.ToLowerInvariant() switch
        {
            "policie" => new Uri(origin, "/?kategorie=policie"),
            "hasici" => new Uri(origin, "/?kategorie=hasici"),
            "armada" => new Uri(origin, "/?kategorie=armada"),
            _ => null
        };
    }

    private static Uri GetPublicOrigin(string publicOrigin)
    {
        if (!TryParsePublicOrigin(publicOrigin, out var origin))
        {
            throw new InvalidOperationException("Seo:PublicOrigin musí obsahovat absolutní HTTPS adresu webu bez cesty, parametrů a přihlašovacích údajů.");
        }

        return origin;
    }

    private static string CreateSharingMetadata(Uri origin)
    {
        const string title = $"{SiteName} – zprávy policie, hasičů a armády";
        const string description = "Procházejte zprávy Policie ČR, hasičů a Armády ČR na jednom místě. Hledejte podle slov i významu a otevřete si původní zprávu přímo u zdroje.";
        const string imageAlt = "Logo a nápis Státní složky nad modrým panoramatem Prahy.";
        var homeUrl = HtmlEncoder.Default.Encode(origin.AbsoluteUri);
        var imageUrl = HtmlEncoder.Default.Encode(new Uri(origin, "/images/og-default.jpg").AbsoluteUri);

        return $"""
                <meta name="description" content="{description}" />
                <meta property="og:type" content="website" />
                <meta property="og:locale" content="cs_CZ" />
                <meta property="og:site_name" content="{SiteName}" />
                <meta property="og:title" content="{title}" />
                <meta property="og:description" content="{description}" />
                <meta property="og:url" content="{homeUrl}" />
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
        var website = new Dictionary<string, string>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "WebSite",
            ["@id"] = new Uri(origin, "#website").AbsoluteUri,
            ["url"] = origin.AbsoluteUri,
            ["name"] = SiteName,
            ["inLanguage"] = "cs-CZ"
        };

        var json = JsonSerializer.Serialize(website);

        return $"""    <script type="application/ld+json">{json}</script>""";
    }

    private static bool TryParsePublicOrigin(string publicOrigin, out Uri origin)
    {
        return Uri.TryCreate(publicOrigin, UriKind.Absolute, out origin)
            && origin.Scheme == Uri.UriSchemeHttps
            && origin.AbsolutePath == "/"
            && origin.Query.Length == 0
            && origin.Fragment.Length == 0
            && origin.UserInfo.Length == 0;
    }
}
