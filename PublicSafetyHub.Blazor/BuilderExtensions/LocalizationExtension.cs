using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PublicSafetyHub.Blazor.Services;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.BuilderExtensions;

public static class LocalizationExtension
{
    extension(IServiceCollection services)
    {
        public void AddLocalizationRegistration()
        {
            services.AddLocalization();
            services.AddScoped<ILanguageService, LanguageService>();
        }
    }

    extension(WebAssemblyHost host)
    {
        public Task InitializeLocalizationAsync()
        {
            return host.Services.GetRequiredService<ILanguageService>().InitializeAsync();
        }
    }
}
