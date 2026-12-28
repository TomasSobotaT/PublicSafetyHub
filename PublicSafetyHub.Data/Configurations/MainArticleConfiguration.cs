using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Data.Configurations;

public class MainArticleConfiguration : IEntityTypeConfiguration<MainArticleEntity>
{
    public void Configure(EntityTypeBuilder<MainArticleEntity> builder)
    {
        builder.HasQueryFilter(mainArticle => !mainArticle.IsDeleted);

        builder.Property(mainArticle => mainArticle.Headline)
            .IsRequired()
            .HasMaxLength(400);

        builder.Property(mainArticle => mainArticle.ImageUrl)
            .HasMaxLength(2048);

        builder.HasOne(mainArticle => mainArticle.Article)
            .WithMany()
            .HasForeignKey(mainArticle => mainArticle.ArticleId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
