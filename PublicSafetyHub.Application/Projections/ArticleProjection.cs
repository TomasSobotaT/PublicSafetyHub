using System.Linq.Expressions;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Application.Projections;

public static class ArticleProjection
{
    public static readonly Expression<Func<ArticleEntity, Article>> Article = article => new Article
    {
        Id = article.Id,
        Title = article.Title,
        Content = article.Content,
        OriginUrl = article.OriginUrl,
        ImageUrl = article.ImageUrl,
        Type = article.Type.ToString(),
        CreatedAt = article.CreatedAt,
        PublishedAt = article.PublishedAt,
        UpdatedAt = article.UpdatedAt
    };
}
