using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PublicSafetyHub.Blazor;
using PublicSafetyHub.Blazor.BuilderExtensions;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddDependencyInjectionRegistration(builder.HostEnvironment.BaseAddress, builder.Configuration, builder.HostEnvironment);

var host = builder.Build();

await host.InitializeLocalizationAsync();
await host.InitializeCookieConsentAsync();
await host.RunAsync();
