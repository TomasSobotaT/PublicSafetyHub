using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpenIddict.EntityFrameworkCore.Models;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Data.Configurations;

public class WebSessionConfiguration : IEntityTypeConfiguration<WebSessionEntity>
{
    public void Configure(EntityTypeBuilder<WebSessionEntity> builder)
    {
        builder.HasQueryFilter(webSession => !webSession.IsDeleted);

        builder.Property(webSession => webSession.SessionIdHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasIndex(webSession => webSession.SessionIdHash)
            .IsUnique();

        builder.Property(webSession => webSession.ProtectedRefreshToken)
            .IsRequired();

        builder.HasOne<OpenIddictEntityFrameworkCoreAuthorization>()
            .WithOne()
            .HasForeignKey<WebSessionEntity>(webSession => webSession.AuthorizationId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
