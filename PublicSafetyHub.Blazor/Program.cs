using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PublicSafetyHub.Blazor;
using PublicSafetyHub.Blazor.BuilderExtensions;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");

builder.AddDependencyInjectionRegistration();
builder.Services.AddAuthRegistration();
builder.Services.AddLocalizationRegistration();

var host = builder.Build();
await host.InitializeLocalizationAsync();
await host.RunAsync();
