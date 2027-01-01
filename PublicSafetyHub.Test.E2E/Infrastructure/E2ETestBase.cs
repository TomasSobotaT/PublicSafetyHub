using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace PublicSafetyHub.Test.E2E.Infrastructure;

public abstract class E2ETestBase : PageTest
{
    public override BrowserNewContextOptions ContextOptions()
    {
        var options = base.ContextOptions();
        options.BaseURL = E2EConfiguration.BaseUrl.AbsoluteUri;
        options.IgnoreHTTPSErrors = true;
        return options;
    }
}
