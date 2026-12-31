using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Test.Integration.Helpers;

public static class DataSeedHelper
{
    public const string RegisteredUserEmail = "registered@example.test";
    private static readonly SemaphoreSlim SeedLock = new(1, 1);

    public static async Task SeedAsync(PublicSafetyHubDbContext dbContext, UserManager<UserEntity> userManager)
    {
        await SeedLock.WaitAsync();

        try
        {
            await SeedArticlesAsync(dbContext);
            await SeedUserAsync(userManager);
        }
        finally
        {
            SeedLock.Release();
        }
    }

    private static async Task SeedUserAsync(UserManager<UserEntity> userManager)
    {
        var normalizedEmail = userManager.NormalizeEmail(RegisteredUserEmail);

        if (await userManager.Users.IgnoreQueryFilters().AnyAsync(user => user.NormalizedEmail == normalizedEmail))
        {
            return;
        }

        var user = new UserEntity
        {
            Email = RegisteredUserEmail,
            UserName = RegisteredUserEmail,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, "Test-Seed-2026!");

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Description)));
        }
    }

    private static async Task SeedArticlesAsync(PublicSafetyHubDbContext dbContext)
    {
        var publishedAt = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        ArticleEntity[] articles =
        [
            new()
            {
                Id = 1,
                Type = ArticleType.Police,
                Title = "Policie hledá svědky dopravní nehody",
                Content = "Nehoda se stala v úterý ráno u nádraží.",
                OriginUrl = "https://example.test/articles/1",
                CreatedAt = publishedAt,
                PublishedAt = publishedAt
            },
            new()
            {
                Id = 2,
                Type = ArticleType.Army,
                Title = "Armáda zahájila přesun techniky",
                Content = "Policie doprovází vojenskou kolonu na cvičiště.",
                OriginUrl = "https://example.test/articles/2",
                CreatedAt = publishedAt.AddHours(1),
                PublishedAt = publishedAt.AddHours(1)
            },
            new()
            {
                Id = 3,
                Type = ArticleType.Firefighters,
                Title = "Hasiči zasahovali u požáru skladu",
                Content = "Dvě jednotky dostaly požár pod kontrolu během hodiny.",
                OriginUrl = "https://example.test/articles/3",
                CreatedAt = publishedAt.AddHours(2),
                PublishedAt = publishedAt.AddHours(2),
                IsDeleted = true
            }
        ];

        var ids = articles.Select(article => article.Id).ToArray();
        var existingIds = await dbContext.Articles
            .IgnoreQueryFilters()
            .Where(article => ids.Contains(article.Id))
            .Select(article => article.Id)
            .ToListAsync();

        dbContext.Articles.AddRange(articles.Where(article => !existingIds.Contains(article.Id)));
        await dbContext.SaveChangesAsync();
    }
}
