using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Constants;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Models.Web;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Localization.Server.Auth;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Application.Services;

public class AuthExternalService(
    UserManager<UserEntity> userManager,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IAuthTransactionService authTransactionService,
    IAuthExternalTransactionService externalAuthTransactionService,
    IEmailService emailService,
    IStringLocalizer<AuthMessages> localizer) : IAuthExternalService
{
    public ApplicationResult<ExternalAuthTransactionTicket> StartExternalLogin(string transactionId, string provider)
    {
        if (provider is not ExternalAuthProviders.Google
            and not ExternalAuthProviders.Microsoft
            and not ExternalAuthProviders.GitHub
            and not ExternalAuthProviders.Facebook)
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        if (!authTransactionService.TryConsumeTransaction(transactionId, out var originalRequest))
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        var ticket = externalAuthTransactionService.CreateTransaction(originalRequest, AuthTransactionPurpose.ExternalLogin, provider);

        if (ticket is null)
        {
            return ResultHelper.Unavailable(localizer["Authorization_Unavailable"]);
        }

        return ticket;
    }

    public ApplicationResult<NoValueResult> CancelExternalRegistration(string transactionId, string flow)
    {
        if (!externalAuthTransactionService.TryCancelRegistration(transactionId, flow))
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        return NoValueResult.Value;
    }

    public async Task<ExternalCallbackResult> HandleExternalCallbackAsync(ExternalCallbackData callback)
    {
        if (callback is null)
        {
            return ExternalCallbackResult.InvalidCallback;
        }

        var user = await userRepository.GetUserByExternalLoginAsync(callback.Provider, callback.ProviderKey);

        if (user is not null)
        {
            if (user.IsDeleted || user.IsBlocked || await userManager.IsLockedOutAsync(user))
            {
                externalAuthTransactionService.TryRemoveTransaction(callback.TransactionId, callback.Flow);
                return ExternalCallbackResult.UnavailableAccount;
            }

            if (!user.EmailConfirmed)
            {
                externalAuthTransactionService.TryRemoveTransaction(callback.TransactionId, callback.Flow);
                return ExternalCallbackResult.EmailConfirmationRequired;
            }

            var securityStamp = await userManager.GetSecurityStampAsync(user);
            var callbackCompleted = externalAuthTransactionService.TryCompleteCallback(callback.TransactionId, callback.Flow, callback.Provider, user.Id, securityStamp);

            return callbackCompleted ? ExternalCallbackResult.ReadyToAuthorize : ExternalCallbackResult.InvalidTransaction;
        }

        var externalLoginExists = await userRepository.ExternalLoginExistsAsync(callback.Provider, callback.ProviderKey);

        if (externalLoginExists)
        {
            externalAuthTransactionService.TryRemoveTransaction(callback.TransactionId, callback.Flow);
            return ExternalCallbackResult.UnavailableAccount;
        }

        var registration = new ExternalRegistrationInfo
        {
            Provider = callback.Provider,
            ProviderKey = callback.ProviderKey,
            Email = callback.Email,
            EmailVerified = callback.EmailVerified,
            HostedDomain = callback.HostedDomain
        };

        if (IsTrustedExternalEmail(registration, callback.Email))
        {
            var accountCreationStarted = externalAuthTransactionService.TryBeginAccountCreation(
                callback.TransactionId, callback.Flow, callback.Provider, ExternalAuthTransactionPhase.WaitingForProvider);

            if (!accountCreationStarted)
            {
                return ExternalCallbackResult.InvalidTransaction;
            }

            var createUserResult = await CreateExternalUserAsync(registration, callback.Email.Trim());

            if (!createUserResult.IsSuccess)
            {
                externalAuthTransactionService.TryRemoveTransaction(callback.TransactionId, callback.Flow);
                return ExternalCallbackResult.UnavailableAccount;
            }

            var createdUser = createUserResult.Value;
            var securityStamp = await userManager.GetSecurityStampAsync(createdUser);
            var accountCreationCompleted = externalAuthTransactionService.TryFinishAccountCreation(callback.TransactionId, callback.Flow, createdUser.Id, securityStamp);

            return accountCreationCompleted ? ExternalCallbackResult.ReadyToAuthorize : ExternalCallbackResult.InvalidTransaction;
        }

        var movedToRegistrationConsent = externalAuthTransactionService.TryMoveToRegistrationConsent(callback);

        return movedToRegistrationConsent
            ? ExternalCallbackResult.RegistrationRequired
            : ExternalCallbackResult.InvalidTransaction;
    }

    public ApplicationResult<ExternalRegistrationResponse> GetExternalRegistration(string transactionId, string flow)
    {
        if (!externalAuthTransactionService.TryGetRegistration(transactionId, flow, out var registration))
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        return new ExternalRegistrationResponse
        {
            Provider = registration.Provider,
            Email = registration.Email,
            EmailVerificationRequired = !IsTrustedExternalEmail(registration, registration.Email)
        };
    }

    public async Task<ApplicationResult<RequestExternalEmailConfirmationResponse>> RequestExternalEmailConfirmationAsync(string transactionId, CompleteExternalRegistrationRequest request)
    {
        if (request is null || !externalAuthTransactionService.TryGetRegistration(transactionId, request.Flow, out var registration))
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        var email = request.Email?.Trim();

        if (!IsValidRegistrationEmail(email))
        {
            return ResultHelper.Validation(localizer["Register_EmailInvalid"]);
        }

        var availabilityResult = await CheckExternalRegistrationAvailabilityAsync(registration, email);

        if (!availabilityResult.IsSuccess)
        {
            return availabilityResult.Error;
        }

        
        var confirmationEmail = availabilityResult.Value?.Email ?? email;

        if (!externalAuthTransactionService.TryCreateEmailConfirmation(transactionId, request.Flow, confirmationEmail, out var confirmationId, out var confirmationCode))
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        var result = await emailService.SendExternalRegistrationConfirmationAsync(confirmationEmail, confirmationCode);

        if (!result.IsSuccess)
        {
            externalAuthTransactionService.TryRemoveEmailConfirmation(confirmationId);
            return result.Error;
        }

        return new RequestExternalEmailConfirmationResponse
        {
            ConfirmationId = confirmationId
        };
    }

    public async Task<ApplicationResult<NoValueResult>> ConfirmExternalEmailAsync(ConfirmExternalEmailRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.ConfirmationId) || string.IsNullOrWhiteSpace(request.ConfirmationCode))
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        if (!externalAuthTransactionService.TryConsumeEmailConfirmation(request.ConfirmationId, request.ConfirmationCode.Trim(), out var registration))
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        var createUserResult = await CreateExternalUserAsync(registration, registration.Email);

        if (!createUserResult.IsSuccess)
        {
            return createUserResult.Error;
        }

        return NoValueResult.Value;
    }

    public async Task<ApplicationResult<CompleteExternalRegistrationResponse>> CompleteExternalRegistrationAsync(string transactionId, CompleteExternalRegistrationRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Flow) || string.IsNullOrWhiteSpace(request.Email))
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        if (!externalAuthTransactionService.TryGetRegistration(transactionId, request.Flow, out var registration))
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        var trimmedEmail = request.Email.Trim();

        if (!IsTrustedExternalEmail(registration, trimmedEmail))
        {
            return ResultHelper.Validation(localizer["Login_ConfirmationRequired"]);
        }

        var accountCreationStarted = externalAuthTransactionService.TryBeginAccountCreation(transactionId, request.Flow, registration.Provider, ExternalAuthTransactionPhase.WaitingForRegistrationConsent);

        if (!accountCreationStarted)
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        var createUserResult = await CreateExternalUserAsync(registration, trimmedEmail);

        if (!createUserResult.IsSuccess)
        {
            externalAuthTransactionService.TryRemoveTransaction(transactionId, request.Flow);
            return createUserResult.Error;
        }

        var user = createUserResult.Value;
        var securityStamp = await userManager.GetSecurityStampAsync(user);
        var accountCreationCompleted = externalAuthTransactionService.TryFinishAccountCreation(transactionId, request.Flow, user.Id, securityStamp);

        if (!accountCreationCompleted)
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        return new CompleteExternalRegistrationResponse
        {
            ResumeUrl = AccountUrl.BuildResumeUrl(request.Flow),
            RequiresEmailVerification = false
        };
    }

    private async Task<ApplicationResult<UserEntity>> CheckExternalRegistrationAvailabilityAsync(ExternalRegistrationInfo registration, string email)
    {
        var externalLoginExists = await userRepository.ExternalLoginExistsAsync(registration.Provider, registration.ProviderKey);

        if (externalLoginExists)
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
        }

        var normalizedEmail = userManager.NormalizeEmail(email);
        var existingUser = await userRepository.GetUserByEmailAsync(normalizedEmail, ignoreQueryFilters: true);

        if (existingUser is not null && !await CanAutoLinkAccountAsync(existingUser))
        {
            return ResultHelper.Validation(localizer["Register_EmailAlreadyRegistered"], EmailConfirmationStatus.EmailAlreadyRegisteredErrorCode);
        }

        return existingUser;
    }

    private async Task<ApplicationResult<UserEntity>> CreateExternalUserAsync(ExternalRegistrationInfo registration, string email)
    {
        var availability = await CheckExternalRegistrationAvailabilityAsync(registration, email);

        if (!availability.IsSuccess)
        {
            return availability.Error;
        }

        var userLoginInfo = new UserLoginInfo(registration.Provider, registration.ProviderKey, registration.Provider);

        if (availability.Value is not null)
        {
            return await LinkExternalLoginAsync(availability.Value, userLoginInfo);
        }

        var user = new UserEntity
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        await unitOfWork.BeginTransactionAsync();

        var createResult = await userManager.CreateAsync(user);

        if (!createResult.Succeeded)
        {
            await unitOfWork.RollbackTransactionAsync();
            return ResultHelper.Validation(createResult.Errors.First().Description);
        }

        var addLoginResult = await userManager.AddLoginAsync(user, userLoginInfo);

        if (!addLoginResult.Succeeded)
        {
            await unitOfWork.RollbackTransactionAsync();
            return ResultHelper.Validation(addLoginResult.Errors.First().Description);
        }

        await unitOfWork.CommitTransactionAsync();

        return user;
    }

    private async Task<ApplicationResult<UserEntity>> LinkExternalLoginAsync(UserEntity user, UserLoginInfo userLoginInfo)
    {
        await unitOfWork.BeginTransactionAsync();

        var addLoginResult = await userManager.AddLoginAsync(user, userLoginInfo);

        if (!addLoginResult.Succeeded)
        {
            await unitOfWork.RollbackTransactionAsync();
            return ResultHelper.Validation(addLoginResult.Errors.First().Description);
        }

        await unitOfWork.CommitTransactionAsync();

        return user;
    }

    private async Task<bool> CanAutoLinkAccountAsync(UserEntity user)
    {
        if (user is null || user.IsDeleted || user.IsBlocked || !user.EmailConfirmed || await userManager.IsLockedOutAsync(user))
        {
            return false;
        }

        return !await userManager.IsInRoleAsync(user, nameof(UserRole.Admin));
    }

    private static bool IsValidRegistrationEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256)
        {
            return false;
        }

        return MailAddress.TryCreate(email, out var address) && address.Address == email;
    }

    private static bool IsTrustedExternalEmail(ExternalRegistrationInfo registration, string submittedEmail)
    {
        if (string.IsNullOrWhiteSpace(registration?.Email) || string.IsNullOrWhiteSpace(submittedEmail))
        {
            return false;
        }

        if (!string.Equals(registration.Email.Trim(), submittedEmail.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return registration.Provider switch
        {
            ExternalAuthProviders.Google => IsTrustedGoogleEmail(registration),
            _ => false
        };
    }

    private static bool IsTrustedGoogleEmail(ExternalRegistrationInfo registration)
    {
        if (!registration.EmailVerified)
        {
            return false;
        }

        return registration.Email.Trim().EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrWhiteSpace(registration.HostedDomain);
    }
}
