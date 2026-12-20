namespace PublicSafetyHub.Blazor.Helpers;

internal sealed record ArticleCategoryHelper(string LabelKey, string Slug, string ArticleType, string LogoUrl, string HeadingKey)
{
    public static IReadOnlyList<ArticleCategoryHelper> Options { get; } =
    [
        new("Category_All", null, null, null, "Heading_Latest"),
        new("Category_Police", ArticleListUrlHelper.Police, "Police", "images/system/Logo-police-small.svg", "Heading_Police"),
        new("Category_Firefighters", ArticleListUrlHelper.Firefighters, "Firefighters", "images/system/Logo-firefighters-small.svg", "Heading_Firefighters"),
        new("Category_Army", ArticleListUrlHelper.Army, "Army", "images/system/Logo-army-small.svg", "Heading_Army")
    ];

    public static ArticleCategoryHelper GetCategoryFromSlug(string slug)
    {
        var normalizedSlug = ArticleListUrlHelper.NormalizeCategorySlug(slug);
        return Options.FirstOrDefault(category => category.Slug == normalizedSlug) ?? Options[0];
    }

    public static ArticleCategoryHelper FindByArticleType(string articleType) => Options.FirstOrDefault(category => category.ArticleType is not null && category.ArticleType == articleType);

    public string Href => Slug is null ? "/" : $"/?{ArticleListUrlHelper.CategoryParameterName}={Slug}";
}
