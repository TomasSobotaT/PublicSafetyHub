namespace PublicSafetyHub.Blazor.Helpers;

internal sealed record ArticleCategoryHelper(string LabelKey, string Slug, string ArticleType, string LogoUrl, string HeadingKey)
{
    public const string QueryParameterName = "kategorie";

    public static IReadOnlyList<ArticleCategoryHelper> Options { get; } =
    [
        new("Category_All", null, null, null, "Heading_Latest"),
        new("Category_Police", "policie", "Police", "images/system/Logo-police-small.svg", "Heading_Police"),
        new("Category_Firefighters", "hasici", "Firefighters", "images/system/Logo-firefighters-small.svg", "Heading_Firefighters"),
        new("Category_Army", "armada", "Army", "images/system/Logo-army-small.svg", "Heading_Army")
    ];

    public static ArticleCategoryHelper GetCategoryFromSlug(string slug) => Options.FirstOrDefault(category => string.Equals(category.Slug, slug, StringComparison.OrdinalIgnoreCase)) ?? Options[0];

    public static ArticleCategoryHelper FindByArticleType(string articleType) => Options.FirstOrDefault(category => category.ArticleType is not null && category.ArticleType == articleType);

    public string Href => Slug is null ? "/" : $"/?{QueryParameterName}={Slug}";
}
