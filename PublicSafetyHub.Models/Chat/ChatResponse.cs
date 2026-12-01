namespace PublicSafetyHub.Models.Chat;

public class ChatResponse
{
    public Guid ConversationId { get; set; }

    public Guid QuestionMessageId { get; set; }

    public long QuestionSequence { get; set; }

    public Guid AnswerMessageId { get; set; }

    public long AnswerSequence { get; set; }

    public string Answer { get; set; }

    public IReadOnlyList<ChatSource> Sources { get; set; } = [];

    public bool IsQuestionTruncated { get; set; }
}
