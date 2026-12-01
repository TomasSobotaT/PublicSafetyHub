using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Data.Configurations;

public class ChatConversationConfiguration : IEntityTypeConfiguration<ChatConversationEntity>
{
    public void Configure(EntityTypeBuilder<ChatConversationEntity> builder)
    {
        builder.HasQueryFilter(conversation => !conversation.IsDeleted);

        builder.Property(conversation => conversation.Title)
            .HasMaxLength(200);

        builder.HasIndex(conversation => conversation.AnonymousOwnerId);

        builder.HasOne(conversation => conversation.User)
            .WithMany()
            .HasForeignKey(conversation => conversation.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
