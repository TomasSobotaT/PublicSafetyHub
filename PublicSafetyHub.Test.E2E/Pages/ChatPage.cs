using Microsoft.Playwright;

namespace PublicSafetyHub.Test.E2E.Pages;

public sealed class ChatPage(IPage page)
{
    public ILocator TriggerButton => page.GetByTestId("chat-trigger");

    public ILocator ChatDialog => page.GetByTestId("chat-dialog");

    public ILocator CloseButton => ChatDialog.GetByTestId("chat-close");

    public ILocator Input => ChatDialog.GetByTestId("chat-input");

    public ILocator SendButton => ChatDialog.GetByTestId("chat-send");

    public ILocator ErrorMessage => ChatDialog.GetByTestId("chat-error");
}
