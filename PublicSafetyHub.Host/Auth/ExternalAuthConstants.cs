namespace PublicSafetyHub.Host.Auth;

public static class ExternalAuthConstants
{
    public const string GoogleProvider = "Google";
    public const string FacebookProvider = "Facebook";
    public const string TransactionIdProperty = "transaction_id";
    public const string ProviderProperty = "provider";
    public const string FlowProperty = "flow";
    public const string StartPath = "/api/v1/auth/external/start";
    public const string VersionedStartPath = "/api/v1.0/auth/external/start";
    public const string CallbackPath = "/api/v1/auth/external/callback";
    public const string ErrorQueryParameter = "external_error";
    public const string CancelledError = "external_cancelled";
    public const string ExpiredError = "external_expired";
    public const string FailedError = "external_failed";
}
