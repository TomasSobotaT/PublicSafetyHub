namespace PublicSafetyHub.Test.E2E.Infrastructure;

public static class E2EConfiguration
{
    public static Uri BaseAddress { get; } = new(
        Environment.GetEnvironmentVariable("PSH_E2E_BASE_URL") ?? "https://localhost:7102/",
        UriKind.Absolute);
}
