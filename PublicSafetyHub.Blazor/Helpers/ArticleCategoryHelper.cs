namespace PublicSafetyHub.Blazor.Helpers;

internal sealed record ArticleCategoryHelper(string Label, string Slug, string ArticleType, string LogoUrl, string Heading)
{
    public const string QueryParameterName = "kategorie";

    public static IReadOnlyList<ArticleCategoryHelper> Options { get; } =
    [
        new("Vše", null, null, null, "Nejnovější zprávy"),
        new("Policie", "policie", "Police", "images/system/Logo-police.png", "Policie ČR"),
        new("Hasiči", "hasici", "Firefighters", "images/system/Logo-firefighters.png", "Hasiči"),
        new("Armáda", "armada", "Army", "images/system/Logo-army.png", "Armáda ČR")
    ];

    public static ArticleCategoryHelper GetCategoryFromSlug(string slug) => Options.FirstOrDefault(category => string.Equals(category.Slug, slug, StringComparison.OrdinalIgnoreCase)) ?? Options[0];

    public static ArticleCategoryHelper FindByArticleType(string articleType) => Options.FirstOrDefault(category => category.ArticleType is not null && category.ArticleType == articleType);

    public string Href => Slug is null ? "/" : $"/?{QueryParameterName}={Slug}";
}
