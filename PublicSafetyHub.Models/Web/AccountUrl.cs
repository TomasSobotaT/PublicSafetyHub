namespace PublicSafetyHub.Models.Web;

public static class AccountUrl
{
    public const string Login = "/login";

    public const string Register = "/register";

    public const string ExternalRegister = "/register/external";

    public const string LoginCallback = "/authentication/login-callback";

    public static IReadOnlyList<string> Routes { get; } = [Login, Register, ExternalRegister, LoginCallback];

    public static string BuildResumeUrl(string flow) => $"/connect/authorize?resume={Uri.EscapeDataString(flow)}";
}
