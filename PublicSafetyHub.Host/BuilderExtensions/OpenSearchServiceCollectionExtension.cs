using Microsoft.Extensions.DependencyInjection.Extensions;
using OpenSearch.Client;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Helpers;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class OpenSearchServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public void AddOpenSearchRegistration(IHostEnvironment environment)
        {
            services.TryAddSingleton<IOpenSearchClient>(provider =>
            {
                var openSearchOptions = provider.GetRequiredService<IOpenSearchOptions>();

                if (!UrlHelper.TryCreateAbsoluteUri(openSearchOptions.Url, out var url))
                {
                    throw new InvalidOperationException("OpenSearchOptions:Url must be an HTTPS service address without credentials, path, query or fragment.");
                }

                var settings = new ConnectionSettings(url).BasicAuthentication(openSearchOptions.Username, openSearchOptions.Password);

                if (environment.IsDevelopment() && url.IsLoopback)
                {
                    settings.ServerCertificateValidationCallback((_, _, _, _) => true);
                }

                return new OpenSearchClient(settings);
            });
        }
    }
}
