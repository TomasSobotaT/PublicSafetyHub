using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Core.Configurations;

namespace PublicSafetyHub.Application.Jobs;

public class MainArticleJob(
    IServiceScopeFactory scopeFactory,
    IArticleImportOptions articleImportOptions,
    IOpenAiOptions openAiOptions,
    ILogger<MainArticleJob> logger) : BackgroundService
{
    private static readonly TimeSpan MorningImportOffset = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(openAiOptions.ApiKey) || string.IsNullOrWhiteSpace(openAiOptions.ChatModel) || string.IsNullOrWhiteSpace(openAiOptions.ImageModel))
        {
            logger.LogWarning("MainArticleJob skipped because OpenAiOptions:ApiKey, ChatModel or ImageModel is missing.");
            return;
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(articleImportOptions.TimeZoneId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var nextRun = GetNextRunUtc(DateTime.UtcNow, articleImportOptions, timeZone);
                logger.LogInformation("Next main article selection at {NextRun} ({TimeZone}).", TimeZoneInfo.ConvertTimeFromUtc(nextRun, timeZone), articleImportOptions.TimeZoneId);

                while (DateTime.UtcNow < nextRun)
                {
                    var delay = nextRun - DateTime.UtcNow;

                    if (delay > TimeSpan.Zero)
                    {
                        await Task.Delay(delay < TimeSpan.FromMinutes(1) ? delay : TimeSpan.FromMinutes(1), stoppingToken);
                    }
                }

                if (!stoppingToken.IsCancellationRequested)
                {
                    await RunAsync();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation("Main article job stopped because the application is shutting down.");
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Main article scheduling failed. It will be retried in one minute.");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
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

    private static DateTime GetNextRunUtc(DateTime dateTimeUtcNow, IArticleImportOptions settings, TimeZoneInfo timeZone)
    {
        var localDate = TimeZoneInfo.ConvertTimeFromUtc(dateTimeUtcNow, timeZone).Date;

        foreach (var date in new[] { localDate, localDate.AddDays(1) })
        {
            var localRun = BuildLocalRunTime(date, settings.MorningTime);

            if (timeZone.IsInvalidTime(localRun))
            {
                continue;
            }

            var utcRun = timeZone.IsAmbiguousTime(localRun)
                ? new DateTimeOffset(localRun, timeZone.GetAmbiguousTimeOffsets(localRun).Max()).UtcDateTime
                : TimeZoneInfo.ConvertTimeToUtc(localRun, timeZone);

            if (utcRun > dateTimeUtcNow)
            {
                return utcRun;
            }
        }

        throw new InvalidOperationException("No future main article selection time was found.");
    }

    private static DateTime BuildLocalRunTime(DateTime date, TimeOnly morningImportTime)
    {
        var runDateTime = date.Add(morningImportTime.ToTimeSpan()).Add(MorningImportOffset);
        return DateTime.SpecifyKind(runDateTime, DateTimeKind.Unspecified);
    }
}
