namespace PublicSafetyHub.Blazor.Models;

internal static class ArticleListUrl
{
    public const string SearchParameterName = "hledat";

    public static string Build(ArticleCategoryOptions category, string searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return category.Href;
        }

        var separator = category.Slug is null ? "?" : "&";
        return $"{category.Href}{separator}{SearchParameterName}={Uri.EscapeDataString(searchText.Trim())}";
    }
}
