using Microsoft.Playwright;

namespace PublicSafetyHub.Test.E2E.Pages;

public sealed class AuthPage(IPage page)
{
    public ILocator AccountMenuToggle => page.GetByTestId("account-menu-toggle");

    public ILocator AccountMenuPanel => page.GetByTestId("account-menu-panel");

    public ILocator LoginMenuButton => AccountMenuPanel.GetByTestId("account-login");

    public ILocator AccountEmail => AccountMenuPanel.GetByTestId("account-email");

    public ILocator LogoutButton => AccountMenuPanel.GetByTestId("account-logout");

    public ILocator EmailInput => page.GetByTestId("login-email");

    public ILocator PasswordInput => page.GetByTestId("login-password");

    public ILocator SubmitButton => page.GetByTestId("login-submit");

    public ILocator Toast => page.GetByTestId("toast");
}
