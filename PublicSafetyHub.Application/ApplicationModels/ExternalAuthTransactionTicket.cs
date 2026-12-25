namespace PublicSafetyHub.Application.ApplicationModels;

public sealed class ExternalAuthTransactionTicket
{
    public string TransactionId { get; set; }

    public string Flow { get; set; }

    public DateTime ExpiresAt { get; set; }
}
