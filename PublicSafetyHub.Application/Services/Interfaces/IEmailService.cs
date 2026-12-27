using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IEmailService
{
    Task<ApplicationResult<NoValueResult>> SendEmailConfirmationAsync(UserEntity user);

    Task<ApplicationResult<NoValueResult>> SendExternalRegistrationConfirmationAsync(string email, string confirmationCode);
}
