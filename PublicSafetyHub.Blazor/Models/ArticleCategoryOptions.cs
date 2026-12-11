namespace PublicSafetyHub.Blazor.Models;

internal sealed record ArticleCategoryOptions(string Label, string Slug, string ArticleType)
{
    public const string QueryParameterName = "kategorie";

    public static IReadOnlyList<ArticleCategoryOptions> Options { get; } =
    [
        new("Vše", null, null),
        new("Policie", "policie", "Police"),
        new("Hasiči", "hasici", "Firefighters"),
        new("Armáda", "armada", "Army")
    ];

    public static ArticleCategoryOptions GetCategoryFromSlug(string slug) => Options.FirstOrDefault(category => string.Equals(category.Slug, slug, StringComparison.OrdinalIgnoreCase)) ?? Options[0];

    public string Href => Slug is null ? "/" : $"/?{QueryParameterName}={Slug}";
}
