namespace PublicSafetyHub.Host.BuilderExtensions;

public static class BlazorExtension
{
    extension(WebApplication app)
    {
        public void MapBlazor()
        {
            foreach (var serverPath in new[] { "/api", "/connect", "/.well-known", "/_framework", "/_content", "/openapi", "/swagger", "/assets", "/css", "/js", "/images" })
            {
                app.MapFallback(serverPath + "/{**path}", () => Results.NotFound());
            }

            app.MapFallbackToFile("{*path:nonfile}", "index.html");
        }
    }
}
