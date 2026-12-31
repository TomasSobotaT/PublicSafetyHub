using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace PublicSafetyHub.Test.E2E.Infrastructure;

public sealed class E2EWebApplicationFactory : WebApplicationFactory<Program>
{
    public E2EWebApplicationFactory()
    {
        UseKestrel(options => options.ListenLocalhost(E2EConfiguration.BaseUrl.Port, endpoint => endpoint.UseHttps()));
        StartServer();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("E2E");
        builder.UseStaticWebAssets();

        using var signingKey = RSA.Create(2048);
        var settings = new ConfigurationBuilder()
            .AddConfiguration(E2EConfiguration.Settings)
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["AuthOptions:SigningPrivateKey"] = signingKey.ExportPkcs8PrivateKeyPem(),
                ["AuthOptions:EncryptionKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            })
            .Build();

        builder.UseConfiguration(settings);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddConfiguration(settings));
        builder.ConfigureServices(services =>
        {
            services.Insert(0, ServiceDescriptor.Singleton<IHostedService, E2EDatabaseInitializer>());
        });
    }
}
