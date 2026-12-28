using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Data.Context;

public interface IPublicSafetyHubDbContext
{
    DbSet<UserEntity> Users { get; }

    DbSet<ArticleEntity> Articles { get; }

    DbSet<MainArticleEntity> MainArticles { get; }

    DbSet<LogEntity> Logs { get; }

    DbSet<ChatConversationEntity> ChatConversations { get; }

    DbSet<ChatMessageEntity> ChatMessages { get; }

    DbSet<ChatAgentSessionEntity> ChatAgentSessions { get; }

    DbSet<WebSessionEntity> WebSessions { get; }

    DbSet<TEntity> Set<TEntity>() where TEntity : class;

    int SaveChanges();

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
