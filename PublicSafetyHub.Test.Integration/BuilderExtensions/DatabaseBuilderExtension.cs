using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PublicSafetyHub.Data.Context;
using PublicSafetyHub.Test.Integration.Helpers;

namespace PublicSafetyHub.Test.Integration.BuilderExtensions;

public static class DatabaseBuilderExtension
{
    extension(IWebHostBuilder builder)
    {
        public void AddTestingDatabaseMigration()
        {
            builder.ConfigureServices(services =>
            {
                services.Insert(0, ServiceDescriptor.Singleton<IHostedService, TestDatabaseMigrationInitializer>());
            });
        }
    }

    private sealed class TestDatabaseMigrationInitializer(IServiceScopeFactory scopeFactory) : IHostedService
    {
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await using var migrationScope = scopeFactory.CreateAsyncScope();
            var dbContext = migrationScope.ServiceProvider.GetRequiredService<PublicSafetyHubDbContext>();
            await dbContext.Database.MigrateAsync(cancellationToken);
            await DataSeedHelper.SeedAsync(dbContext);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
