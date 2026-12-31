using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Test.E2E.Helpers;

internal static class DataSeedHelper
{
    public static async Task SeedAsync(PublicSafetyHubDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.Articles.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var publishedAt = new DateTime(2026, 3, 12, 12, 0, 0, DateTimeKind.Utc);

        foreach (var number in Enumerable.Range(1, 30))
        {
            var published = publishedAt.AddDays(-7 - number);

            dbContext.Articles.Add(new ArticleEntity
            {
                OriginUrl = $"https://example.test/e2e/army-{number}",
                Type = ArticleType.Army,
                Title = $"Testovací článek {number:D2}",
                Content = $"Obsah testovacího článku {number}.",
                CreatedAt = published,
                PublishedAt = published
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
