using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Core.Configurations;

namespace PublicSafetyHub.Application.Jobs;

public class MainArticleJob(IServiceScopeFactory scopeFactory, IOpenAiOptions openAiOptions, ILogger<MainArticleJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(openAiOptions.ApiKey) || string.IsNullOrWhiteSpace(openAiOptions.ChatModel) || string.IsNullOrWhiteSpace(openAiOptions.ImageModel))
        {
            logger.LogWarning("MainArticleJob skipped because OpenAiOptions:ApiKey, ChatModel or ImageModel is missing.");
            return;
        }

        using var timer = new PeriodicTimer(Interval);

        try
        {
            do
            {
                if (stoppingToken.IsCancellationRequested)
                {
                    return;
                }

                await RunAsync();
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Main article job stopped because the application is shutting down.");
        }
    }

    private async Task RunAsync()
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var mainArticleService = scope.ServiceProvider.GetRequiredService<IMainArticleService>();
            await mainArticleService.SelectAndSaveMainArticleAsync(hoursBack: 24);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Main article job failed.");
        }
    }
}
