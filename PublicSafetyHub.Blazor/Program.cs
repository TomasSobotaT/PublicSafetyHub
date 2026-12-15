using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PublicSafetyHub.Blazor;
using PublicSafetyHub.Blazor.Services;
using PublicSafetyHub.Blazor.Services.Interfaces;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<ArticlesService>();
builder.Services.AddScoped<IArticlesService>(services => services.GetRequiredService<ArticlesService>());
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IToastService, ToastService>();

builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<AuthenticationStateProvider, WebAuthenticationStateService>();
builder.Services.AddCascadingAuthenticationState();

var host = builder.Build();
var navigation = host.Services.GetRequiredService<NavigationManager>();
var address = new Uri(navigation.Uri);

if (address.AbsolutePath == "/" && address.Query.Length == 0)
{
    // Hotový výpis od serveru zůstane v DOM, dokud není první odpověď z API připravená pro Blazor.
    await host.Services.GetRequiredService<ArticlesService>().PreloadFirstPageAsync();
}

await host.RunAsync();
