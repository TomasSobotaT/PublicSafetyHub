using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Models.Auth.Requests;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IAuthRegistrationService
{
    Task<ApplicationResult<NoValueResult>> RegisterUserAsync(RegisterUserRequest registerUserRequest);

    Task<ApplicationResult<NoValueResult>> ConfirmEmailAsync(string userId, string confirmationCode);

    Task<ApplicationResult<NoValueResult>> ResendEmailConfirmationAsync(ResendEmailConfirmationRequest request);
}
