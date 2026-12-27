using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Logging;

public sealed class DiagnosticLogger(string categoryName, IServiceProvider serviceProvider) : ILogger
{
    private const string DiagnosticServiceCategory = "PublicSafetyHub.Blazor.Services.DiagnosticService";

    public IDisposable BeginScope<TState>(TState state) where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        if (logLevel == LogLevel.None || string.Equals(categoryName, DiagnosticServiceCategory, StringComparison.Ordinal))
        {
            return false;
        }

        return categoryName.StartsWith("PublicSafetyHub.", StringComparison.Ordinal)
            ? logLevel >= LogLevel.Information
            : logLevel >= LogLevel.Warning;
    }

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception exception,
        Func<TState, Exception, string> formatter)
    {
        if (!IsEnabled(logLevel) || formatter is null)
        {
            return;
        }

        var message = formatter(state, exception);

        if (string.IsNullOrWhiteSpace(message) && exception is null)
        {
            return;
        }

        var diagnosticService = serviceProvider.GetService<IDiagnosticService>();

        if (diagnosticService is null)
        {
            return;
        }

        if (exception is not null || logLevel >= LogLevel.Error)
        {
            var errorType = exception?.GetType().Name ?? logLevel.ToString();
            _ = diagnosticService.PushErrorAsync(errorType, categoryName, message);
            return;
        }

        var attributes = new Dictionary<string, string>
        {
            ["category"] = categoryName
        };

        if (eventId.Id != 0)
        {
            attributes["eventId"] = eventId.Id.ToString();
        }

        var level = MapLevel(logLevel);
        _ = diagnosticService.PushLogAsync(level, message, attributes);
    }

    private static string MapLevel(LogLevel logLevel)
    {
        return logLevel switch
        {
            LogLevel.Trace => "trace",
            LogLevel.Debug => "debug",
            LogLevel.Information => "info",
            LogLevel.Warning => "warn",
            _ => "info"
        };
    }
}
