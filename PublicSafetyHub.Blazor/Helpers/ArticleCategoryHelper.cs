namespace PublicSafetyHub.Blazor.Helpers;

internal sealed record ArticleCategoryHelper(string Label, string Slug, string ArticleType)
{
    public const string QueryParameterName = "kategorie";

    public static IReadOnlyList<ArticleCategoryHelper> Options { get; } =
    [
        new("Vše", null, null),
        new("Policie", "policie", "Police"),
        new("Hasiči", "hasici", "Firefighters"),
        new("Armáda", "armada", "Army")
    ];

    public static ArticleCategoryHelper GetCategoryFromSlug(string slug) => Options.FirstOrDefault(category => string.Equals(category.Slug, slug, StringComparison.OrdinalIgnoreCase)) ?? Options[0];

    public string Href => Slug is null ? "/" : $"/?{QueryParameterName}={Slug}";
}
