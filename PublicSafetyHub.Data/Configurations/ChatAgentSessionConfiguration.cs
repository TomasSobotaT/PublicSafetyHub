using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Data.Configurations;

public class ChatAgentSessionConfiguration : IEntityTypeConfiguration<ChatAgentSessionEntity>
{
    public void Configure(EntityTypeBuilder<ChatAgentSessionEntity> builder)
    {
        builder.HasQueryFilter(session => !session.IsDeleted && !session.Conversation.IsDeleted);

        builder.Property(session => session.AgentName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(session => session.StateJson)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.HasIndex(session => new { session.ConversationId, session.AgentName })
            .IsUnique();

        builder.HasOne(session => session.Conversation)
            .WithMany()
            .HasForeignKey(session => session.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
