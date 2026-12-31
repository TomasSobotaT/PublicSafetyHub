using Microsoft.Playwright;

namespace PublicSafetyHub.Test.E2E.Pages;

public sealed class CookieBanner(IPage page)
{
    public ILocator Banner => page.GetByTestId("cookie-banner");

    public ILocator RejectOptionalButton => Banner.GetByTestId("cookie-reject-optional");

    public ILocator AcceptAllButton => Banner.GetByTestId("cookie-accept-all");
}
