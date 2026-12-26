using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using PublicSafetyHub.Core.Configurations;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class OpenTelemetryServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public void AddOpenTelemetryRegistration(IConfiguration configuration, IWebHostEnvironment environment)
        {
            var options = configuration
                .GetRequiredSection(nameof(OpenTelemetryOptions))
                .Get<OpenTelemetryOptions>();

            if (options is null || !options.Enabled)
            {
                return;
            }

            var protocol = options.Protocol ?? "http/protobuf";

            if (!HasValidOtlpConfiguration(options, protocol, out var endpoint))
            {
                throw new InvalidOperationException("Invalid OpenTelemetry OTLP configuration.");
            }

            var baseUrl = endpoint.AbsoluteUri.TrimEnd('/');
            var serviceName = options.ServiceName ?? "PublicSafetyHub";

            services.AddOpenTelemetry()
                .ConfigureResource(resource => resource
                    .AddService(serviceName)
                    .AddAttributes(
                    [
                        new KeyValuePair<string, object>(
                            "deployment.environment.name",
                            environment.EnvironmentName.ToLowerInvariant())
                    ]))
                .WithMetrics(metrics => metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddOtlpExporter(exporterOptions =>
                    {
                        exporterOptions.Protocol = OtlpExportProtocol.HttpProtobuf;
                        exporterOptions.Endpoint = new Uri($"{baseUrl}/v1/metrics");
                        exporterOptions.Headers = options.Headers;
                    }))
                .WithTracing(tracing => tracing
                    .AddAspNetCoreInstrumentation(instrumentationOptions =>
                    {
                        instrumentationOptions.RecordException = true;
                    })
                    .AddHttpClientInstrumentation(instrumentationOptions =>
                    {
                        instrumentationOptions.RecordException = true;
                    })
                    .AddOtlpExporter(exporterOptions =>
                    {
                        exporterOptions.Protocol = OtlpExportProtocol.HttpProtobuf;
                        exporterOptions.Endpoint = new Uri($"{baseUrl}/v1/traces");
                        exporterOptions.Headers = options.Headers;
                    }));
        }
    }

    private static bool HasValidOtlpConfiguration(OpenTelemetryOptions options, string protocol, out Uri endpoint)
    {
        return Uri.TryCreate(options.Endpoint, UriKind.Absolute, out endpoint)
            && endpoint.Scheme == Uri.UriSchemeHttps
            && string.IsNullOrWhiteSpace(endpoint.UserInfo)
            && string.IsNullOrWhiteSpace(endpoint.Query)
            && string.IsNullOrWhiteSpace(endpoint.Fragment)
            && !string.IsNullOrWhiteSpace(options.Headers)
            && string.Equals(protocol, "http/protobuf", StringComparison.OrdinalIgnoreCase);
    }
}
