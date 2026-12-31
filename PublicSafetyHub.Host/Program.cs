using PublicSafetyHub.Host.BuilderExtensions;
using PublicSafetyHub.Host.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.AddPostgreSqlLogging();
builder.Services.AddGlobalExceptionHandling();
builder.Services.AddLocalizationRegistration();
builder.Services.AddControllers();
builder.Services.AddOpenApiRegistration();
builder.Services.AddDatabase(builder.Configuration, builder.Environment);
builder.Services.AddDependencyInjectionRegistration(builder.Configuration, builder.Environment);
builder.Services.AddHttpClientRegistration();
builder.Services.AddAgents();
builder.Services.AddDataProtectionRegistration(builder.Configuration, builder.Environment);
builder.Services.AddAuthRegistration(builder.Configuration);
builder.Services.AddAiRegistration();
builder.Services.AddOpenSearchRegistration(builder.Environment);
builder.Services.AddOpenTelemetryRegistration(builder.Configuration, builder.Environment);
builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}

app.UseExceptionHandler();
app.UseRequestLocalization();
app.UseHttpsRedirection();
app.UseBlazorFrameworkFiles();
app.UseRouting();
app.UseStaticFiles();
app.UseRateLimiter();
app.UseMiddleware<AuthorizationLoginMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AnonymousUserIdentityMiddleware>();
app.MapControllers();
app.UseOpenApi();
app.MapHealthChecks("/health").ShortCircuit();
app.MapStaticAssets().ShortCircuit();
app.MapBlazor();

await app.RunAsync();
