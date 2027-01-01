using PublicSafetyHub.Test.E2E.Infrastructure;
using PublicSafetyHub.Test.E2E.Pages;
using Xunit;

namespace PublicSafetyHub.Test.E2E.Tests;

[Collection(nameof(E2ECollection))]
[Trait("Category", "E2E")]
[Trait("Feature", "Chat")]
public class ChatTests : E2ETestBase
{
    [Fact]
    public async Task ToggleChat_WhenTriggerIsClicked_ShouldOpenAndCloseDialogAsync()
    {
        var chatPage = new ChatPage(Page);

        await Page.GotoAsync("/");

        await chatPage.TriggerButton.ClickAsync();
        await Expect(chatPage.ChatDialog).ToBeVisibleAsync();

        await chatPage.CloseButton.ClickAsync();
        await Expect(chatPage.ChatDialog).ToBeHiddenAsync();
    }

    [Fact]
    public async Task SendMessage_WhenInputIsEmpty_ShouldKeepSendButtonDisabledAsync()
    {
        var chatPage = new ChatPage(Page);

        await Page.GotoAsync("/");

        await chatPage.TriggerButton.ClickAsync();
        await Expect(chatPage.SendButton).ToBeDisabledAsync();

        await chatPage.Input.FillAsync("   ");
        await Expect(chatPage.SendButton).ToBeDisabledAsync();
    }

    [Fact]
    public async Task SendMessage_WhenOpenAiIsNotConfigured_ShouldDisplayUnavailableErrorAsync()
    {
        var chatPage = new ChatPage(Page);

        await Page.GotoAsync("/");
        await chatPage.TriggerButton.ClickAsync();
        await chatPage.Input.FillAsync("Whats new?");

        var responseTask = Page.WaitForResponseAsync(response =>
            response.Url.Contains("/api/v1/chat", StringComparison.OrdinalIgnoreCase) &&
            response.Request.Method == "POST");

        await chatPage.SendButton.ClickAsync();

        var response = await responseTask;
        Assert.Equal(503, response.Status);
        await Expect(chatPage.ErrorMessage).ToBeVisibleAsync();
    }
}
