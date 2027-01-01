using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Test.E2E.Helpers;

internal static class DataSeedHelper
{
    public const string TestUserEmail = "e2e-user@example.test";
    public const string TestUserPassword = "Test-Seed-2026!";

    public static async Task SeedAsync(PublicSafetyHubDbContext dbContext, UserManager<UserEntity> userManager, CancellationToken cancellationToken)
    {
        await SeedArticlesAsync(dbContext, cancellationToken);
        await SeedUserAsync(userManager, cancellationToken);
    }

    private static async Task SeedUserAsync(UserManager<UserEntity> userManager, CancellationToken cancellationToken)
    {
        var normalizedEmail = userManager.NormalizeEmail(TestUserEmail);

        if (await userManager.Users.IgnoreQueryFilters().AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            return;
        }

        var user = new UserEntity
        {
            Email = TestUserEmail,
            UserName = TestUserEmail,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, TestUserPassword);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Description)));
        }
    }

    private static async Task SeedArticlesAsync(PublicSafetyHubDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.Articles.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var publishedAt = new DateTime(2026, 3, 12, 12, 0, 0, DateTimeKind.Utc);

        foreach (var number in Enumerable.Range(1, 25))
        {
            var published = publishedAt.AddDays(-number);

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

        dbContext.Articles.Add(new ArticleEntity
        {
            OriginUrl = $"https://example.test/e2e/police-{26}",
            Type = ArticleType.Police,
            Title = $"Testovací článek Policie {26:D2}",
            Content = $"Obsah testovacího článku {26}.",
            CreatedAt = publishedAt.AddDays(-26),
            PublishedAt = publishedAt.AddDays(-26)
        });


        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
