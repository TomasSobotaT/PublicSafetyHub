using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PublicSafetyHub.TestsIntegration.BuilderExtensions;

namespace PublicSafetyHub.TestsIntegration.Infrastructure;

public class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.AddTestingConfiguration();
        builder.AddTestingAuthKeys();
        builder.AddTestingDatabaseMigration();
    }
}
