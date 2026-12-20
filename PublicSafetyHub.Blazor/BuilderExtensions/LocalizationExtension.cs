using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.BuilderExtensions;

public static class LocalizationExtension
{
    extension(WebAssemblyHost host)
    {
        public Task InitializeLocalizationAsync()
        {
            return host.Services.GetRequiredService<ILanguageService>().InitializeAsync();
        }
    }
}
