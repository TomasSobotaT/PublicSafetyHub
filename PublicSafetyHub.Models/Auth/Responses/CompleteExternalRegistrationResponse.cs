namespace PublicSafetyHub.Models.Auth.Responses;

public class CompleteExternalRegistrationResponse
{
    public string ResumeUrl { get; set; }

    public bool RequiresEmailVerification { get; set; }
}
