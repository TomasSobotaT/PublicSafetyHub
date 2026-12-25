namespace PublicSafetyHub.Host.Auth;

public static class ExternalAuthConstants
{
    public const string GoogleProvider = "Google";
    public const string FacebookProvider = "Facebook";
    public const string TransactionIdProperty = "transaction_id";
    public const string ProviderProperty = "provider";
    public const string CallbackPath = "/api/v1/auth/external/callback";
}
