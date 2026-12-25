namespace PublicSafetyHub.Models.Auth.Responses;

public class ExternalRegistrationResponse
{
    public string Provider { get; set; }

    public string Email { get; set; }

    public bool EmailVerificationRequired { get; set; }
}
