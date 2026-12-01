using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Data.Configurations;

public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessageEntity>
{
    public void Configure(EntityTypeBuilder<ChatMessageEntity> builder)
    {
        builder.HasQueryFilter(message => !message.IsDeleted && !message.Conversation.IsDeleted);

        builder.Property(message => message.Role)
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(message => message.Content)
            .IsRequired();

        builder.Property(message => message.SourcesJson)
            .HasColumnType("jsonb");

        builder.HasIndex(message => new { message.ConversationId, message.Sequence })
            .IsUnique();

        builder.HasOne(message => message.Conversation)
            .WithMany()
            .HasForeignKey(message => message.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
