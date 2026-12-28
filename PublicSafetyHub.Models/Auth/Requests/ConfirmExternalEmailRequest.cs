namespace PublicSafetyHub.Models.Auth.Requests;

public class ConfirmExternalEmailRequest
{
    public string ConfirmationId { get; set; }

    public string ConfirmationCode { get; set; }
}
