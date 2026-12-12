using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PublicSafetyHub.Blazor;
using PublicSafetyHub.Blazor.Auth;
using PublicSafetyHub.Blazor.Services;
using PublicSafetyHub.Blazor.Services.Interfaces;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");

var baseAddress = new Uri(builder.HostEnvironment.BaseAddress);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<AuthenticationStateProvider, AppAuthenticationStateProvider>();
builder.Services.AddScoped(serviceProvider => new HttpClient(new BearerTokenHandler(serviceProvider.GetRequiredService<IAuthService>(), baseAddress)
{
    InnerHandler = new HttpClientHandler()
})
{
    BaseAddress = baseAddress
});
builder.Services.AddScoped<IArticlesService, ArticlesService>();

await builder.Build().RunAsync();
