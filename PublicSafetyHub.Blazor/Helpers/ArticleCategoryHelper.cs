using PublicSafetyHub.Models.Web;

namespace PublicSafetyHub.Blazor.Helpers;

public sealed record ArticleCategoryHelper(string LabelKey, ArticleRoute Route, string ArticleType, string LogoUrl, string HeadingKey)
{
    public static IReadOnlyList<ArticleCategoryHelper> Options { get; } =
    [
        new("Category_All", ArticleRoute.All, null, null, "Heading_Latest"),
        new("Category_Police", ArticleRoute.PoliceRoute, "Police", "images/system/Logo-police-small.svg", "Heading_Police"),
        new("Category_Firefighters", ArticleRoute.FirefightersRoute, "Firefighters", "images/system/Logo-firefighters-small.svg", "Heading_Firefighters"),
        new("Category_Army", ArticleRoute.ArmyRoute, "Army", "images/system/Logo-army-small.svg", "Heading_Army")
    ];

    public static ArticleCategoryHelper GetCategoryFromSlug(string slug)
    {
        var route = ArticleRoute.Options.FirstOrDefault(x => string.Equals(x.Slug, slug, StringComparison.OrdinalIgnoreCase))
            ?? ArticleRoute.All;
        return Options.First(category => category.Route == route);
    }

    public static ArticleCategoryHelper FindByArticleType(string articleType) => Options.FirstOrDefault(category => category.ArticleType is not null && category.ArticleType == articleType);

    public string Slug => Route.Slug;
    public string TitleKey => Route.TitleKey;
    public string Href => Route.Href;
}
