using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using PublicSafetyHub.Test.Integration.Infrastructure;
using Xunit;

namespace PublicSafetyHub.Test.Integration.Tests;

[Trait("Category", "Integration")]
[Trait("Feature", "Logs")]
public class LogTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    [Fact]
    public async Task GetLogs_WithoutAccessToken_ReturnsUnauthorizedAsync()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost:7102"),
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/v1/admin/logs");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
