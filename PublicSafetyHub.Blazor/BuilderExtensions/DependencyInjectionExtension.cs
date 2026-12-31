using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PublicSafetyHub.Blazor.Configurations;
using PublicSafetyHub.Blazor.Handlers;
using PublicSafetyHub.Blazor.Logging;
using PublicSafetyHub.Blazor.Services;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.BuilderExtensions;

public static class DependencyInjectionExtension
{
    public const string AuthenticatedApiClient = nameof(AuthenticatedApiClient);

    extension(WebAssemblyHostBuilder builder)
    {
        public void AddDependencyInjectionRegistration()
        {
            builder.Services.AddConfigurations(builder.Configuration);
            builder.Services.AddHttpClients(builder.HostEnvironment.BaseAddress);
            builder.Services.AddServices(builder.HostEnvironment);
            builder.Services.AddAuthRegistration();
            builder.Services.AddLocalizationRegistration();
        }
    }

    extension(IServiceCollection services)
    {
        private void AddConfigurations(IConfiguration configuration)
        {
            var analyticsOptions = new AnalyticsOptions();
            configuration.GetSection(nameof(AnalyticsOptions)).Bind(analyticsOptions);
            services.AddSingleton<IAnalyticsOptions>(analyticsOptions);

            var diagnosticOptions = new DiagnosticOptions();
            configuration.GetSection(nameof(DiagnosticOptions)).Bind(diagnosticOptions);
            services.AddSingleton<IDiagnosticOptions>(diagnosticOptions);
        }

        private void AddHttpClients(string baseAddress)
        {
            var apiBaseAddress = new Uri(baseAddress);

            services.AddScoped(provider => new HttpClient(CreateLanguageHandler(provider)) { BaseAddress = apiBaseAddress });
            services.AddKeyedScoped<HttpClient>(AuthenticatedApiClient, (provider, _) =>
            {
                var bearerTokenHandler = new BearerTokenHandler(provider.GetRequiredService<IAuthService>(), apiBaseAddress)
                {
                    InnerHandler = CreateLanguageHandler(provider)
                };

                return new HttpClient(bearerTokenHandler) { BaseAddress = apiBaseAddress };
            });
        }

        private void AddServices(IWebAssemblyHostEnvironment environment)
        {
            if (environment.IsProduction())
            {
                services.AddLogging(logging => logging.ClearProviders());
            }

            services.AddScoped<IArticlesService, ArticlesService>();
            services.AddScoped<IChatService, ChatService>();
            services.AddScoped<IToastService, ToastService>();
            services.AddScoped<ICookieConsentService, CookieConsentService>();
            services.AddScoped<IAnalyticsService, AnalyticsService>();
            services.AddSingleton<IDiagnosticService, DiagnosticService>();
            services.AddSingleton<ILoggerProvider, DiagnosticLoggerProvider>();
        }

        private void AddAuthRegistration()
        {
            services.AddAuthorizationCore();
            services.AddCascadingAuthenticationState();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<AuthenticationStateProvider, WebAuthenticationStateService>();
        }

        private void AddLocalizationRegistration()
        {
            services.AddLocalization();
            services.AddScoped<ILanguageService, LanguageService>();
        }
    }

    private static LanguageHandler CreateLanguageHandler(IServiceProvider provider)
    {
        return new LanguageHandler(provider.GetRequiredService<ILanguageService>())
        {
            InnerHandler = new HttpClientHandler()
        };
    }
}
