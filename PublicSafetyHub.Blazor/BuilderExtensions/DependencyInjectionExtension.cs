using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PublicSafetyHub.Blazor.Services;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.BuilderExtensions;

public static class DependencyInjectionExtension
{
    extension(WebAssemblyHostBuilder builder)
    {
        public void AddDependencyInjectionRegistration()
        {
            builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
            builder.Services.AddScoped<IArticlesService, ArticlesService>();
            builder.Services.AddScoped<IToastService, ToastService>();
        }
    }
}
