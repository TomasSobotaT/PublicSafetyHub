using PublicSafetyHub.Host.BuilderExtensions;
using PublicSafetyHub.Host.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.AddPostgreSqlLogging();
builder.Services.AddGlobalExceptionHandling();
builder.Services.AddLocalizationRegistration();
builder.Services.AddControllers();
builder.Services.AddOpenApiRegistration();
builder.Services.AddDatabase(builder.Configuration, builder.Environment);
builder.Services.AddDependencyInjectionRegistration(builder.Configuration);
builder.Services.AddHttpClientRegistration();
builder.Services.AddAgents();
builder.Services.AddMemoryCache();
builder.Services.AddAuthRegistration(builder.Environment);
builder.Services.AddAiRegistration();
builder.Services.AddOpenSearchRegistration();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}

app.UseRequestLocalization();
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseBlazorFrameworkFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseMiddleware<AuthorizationLoginMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AnonymousUserIdentityMiddleware>();
app.UseOpenApi();
app.MapControllers();
app.MapHealthChecks("/health").ShortCircuit();
app.MapStaticAssets().ShortCircuit();
app.MapBlazor();

await app.RunAsync();
