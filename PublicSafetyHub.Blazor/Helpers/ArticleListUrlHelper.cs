namespace PublicSafetyHub.Blazor.Helpers;

internal static class ArticleListUrlHelper
{
    public const string SearchParameterName = "hledat";
    public const string SearchModeParameterName = "rezim";
    public const string FullText = "FullText";
    public const string Semantic = "Semantic";
    public const string Hybrid = "Hybrid";

    public static string NormalizeSearchMode(string searchMode) => searchMode switch
    {
        Semantic => Semantic,
        Hybrid => Hybrid,
        _ => FullText
    };

    public static string BuildUrl(ArticleCategoryHelper category, string searchText, string searchMode)
    {
        var url = category.Href;
        var separator = category.Slug is null ? "?" : "&";

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            url += $"{separator}{SearchParameterName}={Uri.EscapeDataString(searchText.Trim())}";
            separator = "&";
        }

        var mode = NormalizeSearchMode(searchMode);
        return mode == FullText ? url : $"{url}{separator}{SearchModeParameterName}={mode}";
    }
}
