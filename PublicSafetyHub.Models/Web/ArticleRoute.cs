namespace PublicSafetyHub.Models.Web;

public class ArticleRoute
{
    public const string Home = "/";

    public const string CategoryParameterName = "category";

    public const string SearchParameterName = "search";

    public const string Police = "police";

    public const string Firefighters = "firefighters";

    public const string Army = "army";

    public string Slug { get; init; }

    public string TitleKey { get; init; }

    public string Href => Slug is null ? Home : $"{Home}?{CategoryParameterName}={Slug}";

    public static ArticleRoute All { get; } = new() { TitleKey = "Title_Home" };

    public static ArticleRoute PoliceRoute { get; } = new() { Slug = Police, TitleKey = "Title_Police" };

    public static ArticleRoute FirefightersRoute { get; } = new() { Slug = Firefighters, TitleKey = "Title_Firefighters" };

    public static ArticleRoute ArmyRoute { get; } = new() { Slug = Army, TitleKey = "Title_Army" };

    public static IReadOnlyList<ArticleRoute> Options { get; } = [All, PoliceRoute, FirefightersRoute, ArmyRoute];

}
