using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace PublicSafetyHub.Test.Integration.BuilderExtensions;

public static class ConfigurationBuilderExtension
{
    extension(IWebHostBuilder builder)
    {
        public void AddTestingConfiguration()
        {
            builder.UseEnvironment("Testing");

            var testingConfigPath = Path.Combine(AppContext.BaseDirectory, "appsettings.Testing.json");
            var testingConfig = new ConfigurationBuilder()
                .AddJsonFile(testingConfigPath, optional: false)
                .Build();

            builder.UseSetting("ConnectionStrings:DefaultConnection", testingConfig.GetConnectionString("DefaultConnection"));
            builder.UseSetting("OpenTelemetryOptions:Enabled", "false");

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddJsonFile(testingConfigPath, optional: false);
            });
        }
    }
}
