using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Enums;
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
    IStringLocalizer<AuthMessages> localizer) : IAuthExternalService
{
    public ApplicationResult<ExternalAuthTransactionTicket> StartExternalLogin(string transactionId, string provider)
    {
        if (provider != "Google")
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

    public async Task<ExternalCallbackResult> HandleExternalCallbackAsync(string transactionId, string flow, string provider, string providerKey, string email, bool emailVerified, string hostedDomain)
    {
        var user = await userRepository.GetUserByExternalLoginAsync(provider, providerKey);

        if (user is not null)
        {
            if (user.IsDeleted || user.IsBlocked || await userManager.IsLockedOutAsync(user))
            {
                externalAuthTransactionService.TryRemoveTransaction(transactionId, flow);
                return ExternalCallbackResult.UnavailableAccount;
            }

            if (!user.EmailConfirmed)
            {
                externalAuthTransactionService.TryRemoveTransaction(transactionId, flow);
                return ExternalCallbackResult.EmailConfirmationRequired;
            }

            var securityStamp = await userManager.GetSecurityStampAsync(user);
            var callbackCompleted = externalAuthTransactionService.TryCompleteCallback(transactionId, flow, provider, user.Id, securityStamp);

            return callbackCompleted ? ExternalCallbackResult.ReadyToAuthorize : ExternalCallbackResult.InvalidTransaction;
        }

        var externalLoginExists = await userRepository.ExternalLoginExistsAsync(provider, providerKey);

        if (externalLoginExists)
        {
            externalAuthTransactionService.TryRemoveTransaction(transactionId, flow);
            return ExternalCallbackResult.UnavailableAccount;
        }

        var registration = new ExternalRegistrationInfo
        {
            Provider = provider,
            ProviderKey = providerKey,
            Email = email,
            EmailVerified = emailVerified,
            HostedDomain = hostedDomain
        };

        if (IsTrustedGoogleEmail(registration, email))
        {
            var accountCreationStarted = externalAuthTransactionService.TryBeginAccountCreation(transactionId, flow, provider, ExternalAuthTransactionPhase.WaitingForProvider);

            if (!accountCreationStarted)
            {
                return ExternalCallbackResult.InvalidTransaction;
            }

            var createUserResult = await CreateExternalUserAsync(registration, email.Trim());

            if (!createUserResult.IsSuccess)
            {
                externalAuthTransactionService.TryRemoveTransaction(transactionId, flow);
                return ExternalCallbackResult.UnavailableAccount;
            }

            var createdUser = createUserResult.Value;
            var securityStamp = await userManager.GetSecurityStampAsync(createdUser);
            var accountCreationCompleted = externalAuthTransactionService.TryFinishAccountCreation(transactionId, flow, createdUser.Id, securityStamp);

            return accountCreationCompleted ? ExternalCallbackResult.ReadyToAuthorize : ExternalCallbackResult.InvalidTransaction;
        }

        var movedToRegistrationConsent = externalAuthTransactionService.TryMoveToRegistrationConsent(transactionId, flow, provider, providerKey, email, emailVerified, hostedDomain);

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
            EmailVerificationRequired = !IsTrustedGoogleEmail(registration, registration.Email)
        };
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

        if (!IsTrustedGoogleEmail(registration, trimmedEmail))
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
            ResumeUrl = $"/connect/authorize?resume={request.Flow}",
            RequiresEmailVerification = false
        };
    }

    private async Task<ApplicationResult<UserEntity>> CreateExternalUserAsync(ExternalRegistrationInfo registration, string email)
    {
        var normalizedEmail = userManager.NormalizeEmail(email);
        var emailExists = await userRepository.UserExistsByEmailAsync(normalizedEmail);

        if (emailExists)
        {
            return ResultHelper.Validation(localizer["Register_EmailAlreadyRegistered"], EmailConfirmationStatus.EmailAlreadyRegisteredErrorCode);
        }

        var externalLoginExists = await userRepository.ExternalLoginExistsAsync(registration.Provider, registration.ProviderKey);

        if (externalLoginExists)
        {
            return ResultHelper.Validation(localizer["Authorization_InvalidRequest"]);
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

        var userLoginInfo = new UserLoginInfo(registration.Provider, registration.ProviderKey, registration.Provider);
        var addLoginResult = await userManager.AddLoginAsync(user, userLoginInfo);

        if (!addLoginResult.Succeeded)
        {
            await unitOfWork.RollbackTransactionAsync();
            return ResultHelper.Validation(addLoginResult.Errors.First().Description);
        }

        await unitOfWork.CommitTransactionAsync();

        return user;
    }

    private static bool IsTrustedGoogleEmail(ExternalRegistrationInfo registration, string submittedEmail)
    {
        if (registration is null || !string.Equals(registration.Provider, "Google", StringComparison.Ordinal))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(registration.Email) || string.IsNullOrWhiteSpace(submittedEmail))
        {
            return false;
        }

        if (!string.Equals(registration.Email.Trim(), submittedEmail.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var isGmail = registration.Email.Trim().EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase);
        var isVerifiedWorkspace = registration.EmailVerified && !string.IsNullOrWhiteSpace(registration.HostedDomain);

        return isGmail || isVerifiedWorkspace;
    }
}
