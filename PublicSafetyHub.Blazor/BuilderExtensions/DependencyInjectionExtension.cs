using Microsoft.AspNetCore.Components.Authorization;
using PublicSafetyHub.Blazor.Handlers;
using PublicSafetyHub.Blazor.Services;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.BuilderExtensions;

public static class DependencyInjectionExtension
{
    extension(IServiceCollection services)
    {
        public void AddDependencyInjectionRegistration(string baseAddress)
        {
            services.AddHttpClients(baseAddress);
            services.AddServices();
            services.AddAuthRegistration();
            services.AddLocalizationRegistration();
        }

        private void AddHttpClients(string baseAddress)
        {
            services.AddScoped(provider =>
            {
                var languageHandler = new LanguageHandler(provider.GetRequiredService<ILanguageService>())
                {
                    InnerHandler = new HttpClientHandler()
                };

                return new HttpClient(languageHandler) { BaseAddress = new Uri(baseAddress) };
            });
        }

        private void AddServices()
        {
            services.AddScoped<IArticlesService, ArticlesService>();
            services.AddScoped<IToastService, ToastService>();
        }

        private void AddAuthRegistration()
        {
            services.AddScoped<IAuthService, AuthService>();
            services.AddAuthorizationCore();
            services.AddScoped<AuthenticationStateProvider, WebAuthenticationStateService>();
            services.AddCascadingAuthenticationState();
        }

        private void AddLocalizationRegistration()
        {
            services.AddLocalization();
            services.AddScoped<ILanguageService, LanguageService>();
        }
    }
}
