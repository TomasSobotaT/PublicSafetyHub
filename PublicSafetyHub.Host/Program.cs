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
builder.Services.AddMemoryCache(options => options.SizeLimit = 5000);
builder.Services.AddAuthRegistration(builder.Environment);
builder.Services.AddAiRegistration();
builder.Services.AddOpenSearchRegistration();

var app = builder.Build();

app.UseRequestLocalization();
app.UseExceptionHandler();
app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}

app.UseBlazorFrameworkFiles();
app.UseRouting();
app.UseStaticFiles();
app.UseRateLimiter();
app.UseMiddleware<AuthorizationLoginMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AnonymousUserIdentityMiddleware>();
app.UseOpenApi();
app.MapControllers();
app.MapStaticAssets().ShortCircuit();
app.MapBlazor();

await app.RunAsync();
