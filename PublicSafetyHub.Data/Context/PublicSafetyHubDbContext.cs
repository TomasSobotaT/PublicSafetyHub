using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Data.Context;

public class PublicSafetyHubDbContext(DbContextOptions<PublicSafetyHubDbContext> options)
    : IdentityDbContext<UserEntity, IdentityRole<int>, int>(options), IPublicSafetyHubDbContext
{
    public DbSet<ArticleEntity> Articles { get; set; }

    public DbSet<MainArticleEntity> MainArticles { get; set; }

    public DbSet<LogEntity> Logs { get; set; }

    public DbSet<ChatConversationEntity> ChatConversations { get; set; }

    public DbSet<ChatMessageEntity> ChatMessages { get; set; }

    public DbSet<ChatAgentSessionEntity> ChatAgentSessions { get; set; }

    public DbSet<WebSessionEntity> WebSessions { get; set; }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<DateTime>().HaveColumnType("timestamp with time zone");
        configurationBuilder.Properties<DateTime?>().HaveColumnType("timestamp with time zone");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasPostgresExtension("vector");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PublicSafetyHubDbContext).Assembly);
    }
}
