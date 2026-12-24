using PublicSafetyHub.Blazor.Enums;
using PublicSafetyHub.Models.Chat;

namespace PublicSafetyHub.Blazor.Models;

public sealed class ChatItem
{
    public Guid Id { get; } = Guid.NewGuid();

    public string Question { get; set; }

    public ChatItemState State { get; set; }

    public string StatusText { get; set; }

    public string VisibleAnswer { get; set; }

    public string FullAnswer { get; set; }

    public IReadOnlyList<ChatSource> Sources { get; set; } = [];

    public string ErrorMessage { get; set; }

    public bool IsQuestionTruncated { get; set; }
}
