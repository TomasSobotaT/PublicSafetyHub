using System.Text.Encodings.Web;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class BlazorExtension
{
    extension(WebApplication app)
    {
        public void MapBlazor()
        {
            var homeSharingMetadata = CreateHomeSharingMetadata(app.Configuration["Seo:PublicOrigin"]);
            
            app.MapMethods("/", [HttpMethods.Get, HttpMethods.Head], async Task<IResult> (HttpContext context) =>
            {
                var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");

                if (!index.Exists)
                {
                    return Results.NotFound();
                }

                var query = context.Request.Query;

                if (query.ContainsKey("kategorie") || query.ContainsKey("hledat"))
                {
                    return Results.File(index.CreateReadStream(), "text/html; charset=utf-8");
                }

                using var reader = new StreamReader(index.CreateReadStream());
                var html = await reader.ReadToEndAsync();
                html = html.Replace("</head>", $"{homeSharingMetadata}{Environment.NewLine}</head>", StringComparison.Ordinal);

                return Results.Content(html, "text/html; charset=utf-8");
            }).ExcludeFromDescription();

            foreach (var serverPath in new[] { "/api", "/connect", "/.well-known", "/_framework", "/_content", "/openapi", "/swagger", "/assets", "/css", "/js", "/images" })
            {
                app.MapFallback(serverPath + "/{**path}", () => Results.NotFound());
            }

            app.MapFallbackToFile("{*path:nonfile}", "index.html");
        }
    }

    private static string CreateHomeSharingMetadata(string publicOrigin)
    {
        if (!TryParsePublicOrigin(publicOrigin, out var origin))
        {
            throw new InvalidOperationException("Seo:PublicOrigin musí obsahovat absolutní HTTPS adresu webu bez cesty, parametrů a přihlašovacích údajů.");
        }

        const string title = "Státní složky – zprávy policie, hasičů a armády";
        const string description = "Procházejte zprávy Policie ČR, hasičů a Armády ČR na jednom místě. Hledejte podle slov i významu a otevřete si původní zprávu přímo u zdroje.";
        const string imageAlt = "Logo a nápis Státní složky nad modrým panoramatem Prahy.";
        var homeUrl = HtmlEncoder.Default.Encode(origin.AbsoluteUri);
        var imageUrl = HtmlEncoder.Default.Encode(new Uri(origin, "/images/og-default.jpg").AbsoluteUri);

        return $"""
                <meta name="description" content="{description}" />
                <meta property="og:type" content="website" />
                <meta property="og:locale" content="cs_CZ" />
                <meta property="og:site_name" content="Státní složky" />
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
