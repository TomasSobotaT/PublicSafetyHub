using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class DatabaseServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public void AddDatabase(IConfiguration configuration, IHostEnvironment environment)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Set ConnectionStrings:DefaultConnection using user secrets or environment variables.");

            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            services.AddDbContext<PublicSafetyHubDbContext>(options =>
            {
                options.UseNpgsql(connectionString, npgsql => npgsql.UseVector());
                options.UseOpenIddict();
            });

            services.TryAddScoped<IPublicSafetyHubDbContext>(provider => provider.GetRequiredService<PublicSafetyHubDbContext>());

            services.AddOpenIddict().AddCore(options =>
            {
                options.DisableEntityCaching();
                options.UseEntityFrameworkCore().UseDbContext<PublicSafetyHubDbContext>();
            });

            if (environment.IsDevelopment())
            {
                services.AddHostedService<DatabaseMigrationInitializer>();
            }
        }
    }

    private sealed class DatabaseMigrationInitializer(IServiceScopeFactory scopeFactory) : IHostedService
    {
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await using var migrationScope = scopeFactory.CreateAsyncScope();
            var dbContext = migrationScope.ServiceProvider.GetRequiredService<PublicSafetyHubDbContext>();
            await dbContext.Database.MigrateAsync();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
