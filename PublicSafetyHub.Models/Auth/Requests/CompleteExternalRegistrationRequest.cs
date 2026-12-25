namespace PublicSafetyHub.Models.Auth.Requests;

public class CompleteExternalRegistrationRequest
{
    public string Flow { get; set; }

    public string Email { get; set; }
}
