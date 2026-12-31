using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Models.Auth.Responses;
using PublicSafetyHub.Test.Integration.Helpers;
using PublicSafetyHub.Test.Integration.Infrastructure;
using Xunit;

namespace PublicSafetyHub.Test.Integration.Tests;

[Trait("Category", "Integration")]
[Trait("Feature", "Auth")]
public class AuthTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private const string Origin = "https://localhost:7102";
    private const string WebClientId = "public-safety-hub-web";
    private const string RedirectUri = Origin + "/authentication/login-callback";

    [Fact]
    public async Task Register_WithSmtpDisabled_CreatesUnconfirmedUserAsync()
    {
        using var client = CreateAuthClient();
        var authorization = await PrepareAuthorizationAsync(client);
        var email = $"register-{Guid.NewGuid():N}@example.test";
        const string password = "Test-Register-2026!";

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["transaction_id"] = authorization.TransactionId,
            ["intent"] = "register",
            ["email"] = email,
            ["password"] = password,
            ["confirm_password"] = password
        });

        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();

        try
        {
            client.DefaultRequestHeaders.Add("Origin", Origin);
            using var response = await client.PostAsync("/connect/authorize", form);

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal(EmailConfirmationStatus.SendFailedErrorCode, problem?.Extensions["code"]?.ToString());

            var user = await userManager.FindByEmailAsync(email);
            Assert.NotNull(user);
            Assert.False(user.EmailConfirmed);

            user.EmailConfirmed = true;
            var updatedIdentityResult = await userManager.UpdateAsync(user);

            Assert.True(updatedIdentityResult.Succeeded, string.Join(", ", updatedIdentityResult.Errors.Select(error => error.Description)));
            Assert.True(await userManager.Users.AnyAsync(item => item.Id == user.Id && item.EmailConfirmed));
        }
        finally
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user is not null)
            {
                var deleted = await userManager.DeleteAsync(user);
                Assert.True(deleted.Succeeded, string.Join(", ", deleted.Errors.Select(error => error.Description)));
            }
        }
    }

    [Fact]
    public async Task Register_WithExistingEmail_ReturnsBadRequestAsync()
    {
        using var client = CreateAuthClient();
        var authorization = await PrepareAuthorizationAsync(client);
        const string password = "Test-Register-2026!";

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["transaction_id"] = authorization.TransactionId,
            ["intent"] = "register",
            ["email"] = DataSeedHelper.RegisteredUserEmail,
            ["password"] = password,
            ["confirm_password"] = password
        });

        client.DefaultRequestHeaders.Add("Origin", Origin);
        using var response = await client.PostAsync("/connect/authorize", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(EmailConfirmationStatus.EmailAlreadyRegisteredErrorCode, problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Login_WithConfirmedAdmin_ReturnsAccessTokenAsync()
    {
        using var client = CreateAuthClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();
        var email = $"login-{Guid.NewGuid():N}@example.test";
        const string password = "Test-Login-2026!";

        var user = new UserEntity
        {
            Email = email,
            UserName = email,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var createdIdentityResult = await userManager.CreateAsync(user, password);
        Assert.True(createdIdentityResult.Succeeded, string.Join(", ", createdIdentityResult.Errors.Select(error => error.Description)));

        try
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
            await AssignAdminRoleAsync(userManager, roleManager, user);

            var authorization = await PrepareAuthorizationAsync(client);

            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["transaction_id"] = authorization.TransactionId,
                ["intent"] = "login",
                ["email"] = email,
                ["password"] = password
            });

            client.DefaultRequestHeaders.Add("Origin", Origin);
            using var response = await client.PostAsync("/connect/authorize", form);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            var location = response.Headers.Location;
            Assert.NotNull(location);
            Assert.Equal(RedirectUri, location.GetLeftPart(UriPartial.Path));

            var query = QueryHelpers.ParseQuery(location.Query);
            Assert.Equal(authorization.State, query["state"].ToString());
            var code = query["code"].ToString();
            Assert.False(string.IsNullOrWhiteSpace(code));

            using var tokenForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = WebClientId,
                ["code"] = code,
                ["code_verifier"] = authorization.CodeVerifier,
                ["redirect_uri"] = RedirectUri
            });

            using var tokenResponse = await client.PostAsync("/api/v1/auth/token", tokenForm);
            Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);

            var token = await tokenResponse.Content.ReadFromJsonAsync<TokenResponse>();

            Assert.NotNull(token);
            Assert.False(string.IsNullOrWhiteSpace(token.AccessToken));
            Assert.Equal("Bearer", token.TokenType, ignoreCase: true);
            Assert.True(token.ExpiresIn > 0);

            await VerifyAdminUsersAccessAsync(client, token.AccessToken);
        }
        finally
        {
            var deleted = await userManager.DeleteAsync(user);
            Assert.True(deleted.Succeeded, string.Join(", ", deleted.Errors.Select(error => error.Description)));
        }
    }

    [Fact]
    public async Task GetUsers_WithoutAccessToken_ReturnsUnauthorizedAsync()
    {
        using var client = CreateAuthClient();
        using var response = await client.GetAsync("/api/v1/admin/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task VerifyAdminUsersAccessAsync(HttpClient client, string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/users");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task AssignAdminRoleAsync(UserManager<UserEntity> userManager, RoleManager<IdentityRole<int>> roleManager, UserEntity user)
    {
        const string roleName = "Admin";

        if (!await roleManager.RoleExistsAsync(roleName))
        {
            var created = await roleManager.CreateAsync(new IdentityRole<int>(roleName));
            Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(error => error.Description)));
        }

        if (!await userManager.IsInRoleAsync(user, roleName))
        {
            var assigned = await userManager.AddToRoleAsync(user, roleName);
            Assert.True(assigned.Succeeded, string.Join(", ", assigned.Errors.Select(error => error.Description)));
        }
    }

    private HttpClient CreateAuthClient()
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(Origin),
            AllowAutoRedirect = false
        });
    }

    private static async Task<(string TransactionId, string State, string CodeVerifier)> PrepareAuthorizationAsync(HttpClient client)
    {
        var state = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var codeVerifier = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var codeChallenge = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier)));
        var authorizationUrl = QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string>
        {
            ["client_id"] = WebClientId,
            ["redirect_uri"] = RedirectUri,
            ["response_type"] = "code",
            ["scope"] = "roles offline_access public-safety-hub-api",
            ["state"] = state,
            ["code_challenge"] = codeChallenge,
            ["code_challenge_method"] = "S256"
        });

        using var authorizationResponse = await client.GetAsync(authorizationUrl);
        Assert.Equal(HttpStatusCode.OK, authorizationResponse.StatusCode);

        var transaction = await authorizationResponse.Content.ReadFromJsonAsync<AuthorizationTransactionResponse>();
        Assert.False(string.IsNullOrWhiteSpace(transaction?.TransactionId));

        return (transaction.TransactionId, state, codeVerifier);
    }
}
