using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PublicSafetyHub.Test.Integration.BuilderExtensions;

namespace PublicSafetyHub.Test.Integration.Infrastructure;

public class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.AddTestingConfiguration();
        builder.AddTestingAuthKeys();
        builder.AddTestingDatabaseMigration();
    }
}
