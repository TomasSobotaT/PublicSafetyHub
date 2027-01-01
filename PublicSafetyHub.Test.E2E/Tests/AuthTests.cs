using PublicSafetyHub.Test.E2E.Helpers;
using PublicSafetyHub.Test.E2E.Infrastructure;
using PublicSafetyHub.Test.E2E.Pages;
using Xunit;

namespace PublicSafetyHub.Test.E2E.Tests;

[Collection(nameof(E2ECollection))]
[Trait("Category", "E2E")]
[Trait("Feature", "Auth")]
public class AuthTests : E2ETestBase
{
    [Fact]
    public async Task LoginReloadAndLogout_ShouldPersistSessionAndClearItAsync()
    {
        var authPage = new AuthPage(Page);

        await Page.GotoAsync("/");
        await authPage.AccountMenuToggle.ClickAsync();
        await Expect(authPage.AccountMenuPanel).ToBeVisibleAsync();
        await authPage.LoginMenuButton.ClickAsync();

        await authPage.EmailInput.FillAsync(DataSeedHelper.TestUserEmail);
        await authPage.PasswordInput.FillAsync(DataSeedHelper.TestUserPassword);
        await authPage.SubmitButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"/$"));

        await authPage.AccountMenuToggle.ClickAsync();
        await Expect(authPage.AccountMenuPanel).ToBeVisibleAsync();
        await Expect(authPage.AccountEmail).ToContainTextAsync(DataSeedHelper.TestUserEmail);

        var refreshTask = Page.WaitForResponseAsync(response =>
            response.Url.Contains("/api/v1/auth/web/refresh", StringComparison.OrdinalIgnoreCase) &&
            response.Request.Method == "POST");

        await Page.ReloadAsync();
        await refreshTask;

        await authPage.AccountMenuToggle.ClickAsync();
        await Expect(authPage.AccountMenuPanel).ToBeVisibleAsync();
        await Expect(authPage.AccountEmail).ToContainTextAsync(DataSeedHelper.TestUserEmail);

        await authPage.LogoutButton.ClickAsync();
        await Page.ReloadAsync();
        await authPage.AccountMenuToggle.ClickAsync();
        await Expect(authPage.AccountMenuPanel).ToBeVisibleAsync();
        await Expect(authPage.LoginMenuButton).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Login_WhenPasswordIsInvalid_ShouldShowErrorAndAllowRetryAsync()
    {
        var authPage = new AuthPage(Page);

        await Page.GotoAsync("/");
        await authPage.AccountMenuToggle.ClickAsync();
        await Expect(authPage.AccountMenuPanel).ToBeVisibleAsync();
        await authPage.LoginMenuButton.ClickAsync();

        await authPage.EmailInput.FillAsync(DataSeedHelper.TestUserEmail);
        await authPage.PasswordInput.FillAsync("WrongPassword123!");
        await authPage.SubmitButton.ClickAsync();
        await Expect(authPage.Toast).ToBeVisibleAsync();

        await authPage.EmailInput.FillAsync(DataSeedHelper.TestUserEmail);
        await authPage.PasswordInput.FillAsync(DataSeedHelper.TestUserPassword);
        await authPage.SubmitButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"/$"));
    }
}
