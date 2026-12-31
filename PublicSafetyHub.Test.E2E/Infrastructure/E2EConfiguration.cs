using Microsoft.Extensions.Configuration;

namespace PublicSafetyHub.Test.E2E.Infrastructure;

public static class E2EConfiguration
{
    internal static IConfiguration Settings { get; } = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.E2E.json")
        .Build();

    public static Uri BaseUrl { get; } = new(Settings["Seo:PublicOrigin"], UriKind.Absolute);
}
