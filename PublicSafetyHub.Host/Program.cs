using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Data.Context;
using PublicSafetyHub.Host.BuilderExtensions;
using PublicSafetyHub.Host.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.AddPostgreSqlLogging();
builder.Services.AddGlobalExceptionHandling();
builder.Services.AddControllers();
builder.Services.AddOpenApiRegistration();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddDependencyInjectionRegistration(builder.Configuration);
builder.Services.AddHttpClientRegistration();
builder.Services.AddAgents();
builder.Services.AddAuthRegistration();
builder.Services.AddAiRegistration();
builder.Services.AddOpenSearchRegistration();

var app = builder.Build();

// TODO: remove after using GitHub Actions.
await using (var migrationScope = app.Services.CreateAsyncScope())
{
    var dbContext = migrationScope.ServiceProvider.GetRequiredService<PublicSafetyHubDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseRouting();
app.UseRateLimiter();
app.UseMiddleware<AuthorizationLoginMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseOpenApi();
app.MapControllers();

await app.RunAsync();
