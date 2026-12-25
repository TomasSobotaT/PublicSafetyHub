using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Localization.Server.Auth;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Application.Services;

public class AuthRegistrationService(
    UserManager<UserEntity> userManager,
    IUserRepository userRepository,
    IEmailService emailService,
    IValidator<RegisterUserRequest> registerUserRequestValidator,
    IValidator<ResendEmailConfirmationRequest> resendEmailConfirmationRequestValidator,
    PartitionedRateLimiter<int> emailConfirmationRateLimiter,
    IStringLocalizer<AuthMessages> localizer)
    : IAuthRegistrationService
{
    public async Task<ApplicationResult<NoValueResult>> RegisterUserAsync(RegisterUserRequest registerUserRequest)
    {
        var validationResult = await registerUserRequestValidator.ValidateAsync(registerUserRequest);

        if (!validationResult.IsValid)
        {
            return ResultHelper.Validation(validationResult.Errors[0].ErrorMessage);
        }

        var email = registerUserRequest.Email.Trim();
        var normalizedEmail = userManager.NormalizeEmail(email);
        var emailExists = await userRepository.UserExistsByEmailAsync(normalizedEmail);

        if (emailExists)
        {
            return ResultHelper.Validation(localizer["Register_EmailAlreadyRegistered"], EmailConfirmationStatus.EmailAlreadyRegisteredErrorCode);
        }

        var user = new UserEntity
        {
            UserName = email,
            Email = email,
            EmailConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
        var result = await userManager.CreateAsync(user, registerUserRequest.Password);

        if (!result.Succeeded)
        {
            return MapIdentityErrors(result);
        }

        return await emailService.SendEmailConfirmationAsync(user);
    }

    public async Task<ApplicationResult<NoValueResult>> ConfirmEmailAsync(string userId, string confirmationCode)
    {
        var invalidLinkMessage = localizer["Email_InvalidConfirmationLink"];

        if (!int.TryParse(userId, out var parsedUserId) || parsedUserId <= 0 || !TryDecodeEmailConfirmationToken(confirmationCode, out var confirmationToken))
        {
            return ResultHelper.Validation(invalidLinkMessage);
        }

        var user = await userRepository.GetAsync(parsedUserId);

        if (user is null || user.IsDeleted || user.IsBlocked)
        {
            return ResultHelper.Validation(invalidLinkMessage);
        }

        var result = await userManager.ConfirmEmailAsync(user, confirmationToken);

        return result.Succeeded ? NoValueResult.Value : ResultHelper.Validation(invalidLinkMessage);
    }

    public async Task<ApplicationResult<NoValueResult>> ResendEmailConfirmationAsync(ResendEmailConfirmationRequest request)
    {
        var validation = await resendEmailConfirmationRequestValidator.ValidateAsync(request);

        if (!validation.IsValid)
        {
            return ResultHelper.Validation(validation.Errors[0].ErrorMessage);
        }

        var normalizedEmail = userManager.NormalizeEmail(request.Email.Trim());
        var user = await userRepository.GetUserByEmailAsync(normalizedEmail);

        if (user is null || user.EmailConfirmed || user.IsDeleted || user.IsBlocked)
        {
            return NoValueResult.Value;
        }

        using var rateLimitLease = emailConfirmationRateLimiter.AttemptAcquire(user.Id);

        if (rateLimitLease.IsAcquired)
        {
            return await emailService.SendEmailConfirmationAsync(user);
        }

        return NoValueResult.Value;
    }

    private static bool TryDecodeEmailConfirmationToken(string confirmationCode, out string confirmationToken)
    {
        confirmationToken = null;

        if (string.IsNullOrWhiteSpace(confirmationCode))
        {
            return false;
        }

        try
        {
            var tokenBytes = WebEncoders.Base64UrlDecode(confirmationCode);
            confirmationToken = Encoding.UTF8.GetString(tokenBytes);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private ApplicationError MapIdentityErrors(IdentityResult result)
    {
        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return ResultHelper.Validation(localizer["Register_EmailAlreadyRegistered"], EmailConfirmationStatus.EmailAlreadyRegisteredErrorCode);
        }

        if (result.Errors.Any(error => error.Code == "ConcurrencyFailure"))
        {
            return ResultHelper.Validation(localizer["Register_AccountChanged"]);
        }

        var message = result.Errors.Select(error => error.Description).FirstOrDefault() ?? localizer["Register_AccountRequirements"];
        return ResultHelper.Validation(message);
    }
}
