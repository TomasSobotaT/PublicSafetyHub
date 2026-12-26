namespace PublicSafetyHub.Core.Helpers;

public static class AccountUrlHelper
{
    public const string Login = "/login";

    public const string Register = "/register";

    public const string ExternalRegister = "/register/external";

    public const string LoginCallback = "/authentication/login-callback";

    public static IReadOnlyList<string> Routes { get; } = [Login, Register, ExternalRegister, LoginCallback];
}
