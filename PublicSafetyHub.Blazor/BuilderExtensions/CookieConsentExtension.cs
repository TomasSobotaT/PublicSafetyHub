using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.BuilderExtensions;

public static class CookieConsentExtension
{
    extension(WebAssemblyHost host)
    {
        public Task InitializeCookieConsentAsync()
        {
            return host.Services.GetRequiredService<ICookieConsentService>().InitializeAsync();
        }
    }
}
