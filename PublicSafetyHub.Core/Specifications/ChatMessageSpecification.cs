using System.Linq.Expressions;
using PublicSafetyHub.Base.Specifications;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Core.Specifications;

public class ChatMessageSpecification : Specification<ChatMessageEntity>
{
    public Guid ConversationId { get; set; }

    public int? UserId { get; set; }

    public Guid? AnonymousOwnerId { get; set; }

    public long? BeforeSequence { get; set; }

    public long? AfterSequence { get; set; }

    protected override Expression<Func<ChatMessageEntity, object>> IdSelector => message => message.Id;

    protected override Expression<Func<ChatMessageEntity, object>> DefaultOrderBy => message => message.Sequence;

    protected override bool DefaultSortDescending => !AfterSequence.HasValue;

    protected override IReadOnlyDictionary<string, Expression<Func<ChatMessageEntity, object>>> SortColumns => AllowedSorts;

    private static readonly IReadOnlyDictionary<string, Expression<Func<ChatMessageEntity, object>>> AllowedSorts =
        new Dictionary<string, Expression<Func<ChatMessageEntity, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            [nameof(ChatMessageEntity.Sequence)] = message => message.Sequence,
        };

    public override IEnumerable<Expression<Func<ChatMessageEntity, bool>>> GetCriteria()
    {
        var criteria = new List<Expression<Func<ChatMessageEntity, bool>>>
        {
            message => message.ConversationId == ConversationId,
        };

        if (UserId.HasValue)
        {
            var userId = UserId.Value;
            criteria.Add(message => message.Conversation.UserId == userId && message.Conversation.AnonymousOwnerId == null);
        }
        else if (AnonymousOwnerId.HasValue)
        {
            var anonymousOwnerId = AnonymousOwnerId.Value;
            criteria.Add(message => message.Conversation.UserId == null && message.Conversation.AnonymousOwnerId == anonymousOwnerId);
        }
        else
        {
            criteria.Add(message => false);
        }

        if (BeforeSequence.HasValue)
        {
            var beforeSequence = BeforeSequence.Value;
            criteria.Add(message => message.Sequence < beforeSequence);
        }

        if (AfterSequence.HasValue)
        {
            var afterSequence = AfterSequence.Value;
            criteria.Add(message => message.Sequence > afterSequence);
        }

        return criteria;
    }
}
