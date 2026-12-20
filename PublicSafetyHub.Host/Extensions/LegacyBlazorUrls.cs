using Microsoft.Extensions.Primitives;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Host.Extensions;

internal static class LegacyBlazorUrls
{
    public const string Login = "/prihlaseni";
    public const string Register = "/registrace";
    private const string LegacyEmailConfirmation = "potvrzeni-emailu";

    private static readonly IReadOnlyDictionary<string, string> ArticleQueryNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["kategorie"] = ArticleListUrlHelper.CategoryParameterName,
        ["hledat"] = ArticleListUrlHelper.SearchParameterName,
        ["rezim"] = ArticleListUrlHelper.SearchModeParameterName,
        ["od"] = ArticleListUrlHelper.PublishedFromParameterName,
        ["do"] = ArticleListUrlHelper.PublishedToParameterName
    };

    public static string GetRedirectPath(HttpRequest request)
    {
        var path = request.Path.Value?.TrimEnd('/').ToLowerInvariant();
        if (path == string.Empty && ArticleQueryNames.Keys.Any(request.Query.ContainsKey))
        {
            var query = new Dictionary<string, StringValues>(request.Query, StringComparer.OrdinalIgnoreCase);
            foreach (var (oldName, newName) in ArticleQueryNames)
            {
                RenameQueryParameter(query, oldName, newName);
            }

            var categoryName = ArticleListUrlHelper.CategoryParameterName;
            if (query.TryGetValue(categoryName, out var category) && category.Count == 1)
            {
                var normalized = ArticleListUrlHelper.NormalizeCategorySlug(category[0]);
                if (normalized is not null)
                {
                    query[categoryName] = normalized;
                }
            }

            return "/" + QueryString.Create(query);
        }

        if (path is not (Login or Register or AccountUrlHelper.Login))
        {
            return null;
        }

        var newPath = path == Register ? AccountUrlHelper.Register : AccountUrlHelper.Login;
        if (!request.Query.ContainsKey(LegacyEmailConfirmation))
        {
            return path == newPath ? null : newPath + request.QueryString;
        }

        var accountQuery = new Dictionary<string, StringValues>(request.Query, StringComparer.OrdinalIgnoreCase);
        var statusName = EmailConfirmationStatus.QueryParameter;
        RenameQueryParameter(accountQuery, LegacyEmailConfirmation, statusName);

        accountQuery[statusName] = accountQuery[statusName].ToString() switch
        {
            "potvrzeno" => EmailConfirmationStatus.Confirmed,
            "neplatne" => EmailConfirmationStatus.Invalid,
            _ => accountQuery[statusName]
        };

        return newPath + QueryString.Create(accountQuery);
    }

    private static void RenameQueryParameter(Dictionary<string, StringValues> query, string oldName, string newName)
    {
        if (query.Remove(oldName, out var value))
        {
            // Pokud odkaz obsahuje oba názvy, nový parametr má přednost.
            query.TryAdd(newName, value);
        }
    }
}
