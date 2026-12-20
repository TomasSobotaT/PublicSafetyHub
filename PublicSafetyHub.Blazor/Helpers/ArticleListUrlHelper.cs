using System.Globalization;

namespace PublicSafetyHub.Blazor.Helpers;

public static class ArticleListUrlHelper
{
    public const int PageSize = 20;
    public const string CategoryParameterName = "category";
    public const string SearchParameterName = "search";
    public const string SearchModeParameterName = "searchMode";
    public const string PublishedFromParameterName = "publishedFrom";
    public const string PublishedToParameterName = "publishedTo";
    public const string Police = "police";
    public const string Firefighters = "firefighters";
    public const string Army = "army";
    public const string DateFormat = "yyyy-MM-dd";
    public const string FullText = "FullText";
    public const string Semantic = "Semantic";
    public const string Hybrid = "Hybrid";

    public static string NormalizeCategorySlug(string slug) => slug?.ToLowerInvariant() switch
    {
        Police or "policie" => Police,
        Firefighters or "hasici" => Firefighters,
        Army or "armada" => Army,
        _ => null
    };

    public static string NormalizeSearchMode(string searchMode) => searchMode switch
    {
        Semantic => Semantic,
        Hybrid => Hybrid,
        _ => FullText
    };

    public static DateOnly? ParseDate(string value)
    {
        return DateOnly.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    public static string FormatDate(DateOnly? date)
    {
        return date?.ToString(DateFormat, CultureInfo.InvariantCulture);
    }

    internal static string BuildUrl(
        ArticleCategoryHelper category,
        string searchText,
        string searchMode,
        DateOnly? publishedFrom = null,
        DateOnly? publishedTo = null)
    {
        var url = category.Href;
        var separator = category.Slug is null ? "?" : "&";

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            url += $"{separator}{SearchParameterName}={Uri.EscapeDataString(searchText.Trim())}";
            separator = "&";
        }

        var mode = NormalizeSearchMode(searchMode);

        if (mode != FullText)
        {
            url += $"{separator}{SearchModeParameterName}={mode}";
            separator = "&";
        }

        if (publishedFrom.HasValue)
        {
            url += $"{separator}{PublishedFromParameterName}={FormatDate(publishedFrom)}";
            separator = "&";
        }

        if (publishedTo.HasValue)
        {
            url += $"{separator}{PublishedToParameterName}={FormatDate(publishedTo)}";
        }

        return url;
    }
}
