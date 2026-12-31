using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Helpers;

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

            var useLocalOtlp = environment.IsDevelopment() && !string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

            if (!useLocalOtlp && (options is null || !options.Enabled))
            {
                return;
            }

            Uri endpoint = null;

            if (!useLocalOtlp)
            {
                var protocol = options.Protocol ?? "http/protobuf";

                if (!UrlHelper.HasValidOtlpConfiguration(options, protocol, out endpoint))
                {
                    throw new InvalidOperationException("Invalid OpenTelemetry OTLP configuration.");
                }
            }

            var baseUrl = endpoint?.AbsoluteUri.TrimEnd('/');
            var serviceName = options?.ServiceName ?? "PublicSafetyHub";

            services.AddOpenTelemetry()
                .ConfigureResource(resource => resource
                    .AddService(serviceName)
                    .AddAttributes(
                    [
                        new KeyValuePair<string, object>(
                            "deployment.environment.name",
                            environment.EnvironmentName.ToLowerInvariant())
                    ]))
                .WithMetrics(metrics =>
                {
                    metrics
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddRuntimeInstrumentation();

                    if (useLocalOtlp)
                    {
                        metrics.AddOtlpExporter();
                    }
                    else
                    {
                        metrics.AddOtlpExporter(exporterOptions =>
                        {
                            exporterOptions.Protocol = OtlpExportProtocol.HttpProtobuf;
                            exporterOptions.Endpoint = new Uri($"{baseUrl}/v1/metrics");
                            exporterOptions.Headers = options.Headers;
                        });
                    }
                })
                .WithTracing(tracing =>
                {
                    tracing
                        .AddAspNetCoreInstrumentation(instrumentationOptions =>
                        {
                            instrumentationOptions.RecordException = true;
                        })
                        .AddHttpClientInstrumentation(instrumentationOptions =>
                        {
                            instrumentationOptions.RecordException = true;
                        });

                    if (useLocalOtlp)
                    {
                        tracing.AddOtlpExporter();
                    }
                    else
                    {
                        tracing.AddOtlpExporter(exporterOptions =>
                        {
                            exporterOptions.Protocol = OtlpExportProtocol.HttpProtobuf;
                            exporterOptions.Endpoint = new Uri($"{baseUrl}/v1/traces");
                            exporterOptions.Headers = options.Headers;
                        });
                    }
                });
        }
    }
}
