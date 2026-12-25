using Asp.Versioning;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OpenIddict.Abstractions;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Host.Auth;
using PublicSafetyHub.Host.Extensions;
using PublicSafetyHub.Models.Auth.Requests;
using PublicSafetyHub.Models.Auth.Responses;

namespace PublicSafetyHub.Host.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
[Authorize(Policy = "ApiAccess")]
[EnableRateLimiting("Auth")]
[ProducesResponseType(StatusCodes.Status200OK)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
public class AuthController(IAuthService authService, IAuthExternalService externalAuthService, IAuthRegistrationService registrationService, ITokenService tokenService, IAuthOptions authOptions, IGoogleAuthOptions googleAuthOptions, IAuthExternalTransactionService externalAuthTransactionService, IWebSessionService webSessionService) : ControllerBase
{
    [AllowAnonymous]
    [ApiVersionNeutral]
    [HttpGet("~/connect/authorize")]
    [ProducesResponseType<AuthorizationTransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> PrepareAuthorizationAsync()
    {
        var result = await authService.PrepareAuthorizationAsync();
        return result.ToOpenIddictActionResult();
    }

    [AllowAnonymous]
    [ApiVersionNeutral]
    [HttpPost("~/connect/authorize")]
    [Consumes("application/x-www-form-urlencoded")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> AuthorizeAsync()
    {
        var result = await authService.AuthorizeAsync();
        return result.ToOpenIddictActionResult();
    }

    [AllowAnonymous]
    [HttpPost("external/start")]
    [Consumes("application/x-www-form-urlencoded")]
    [RequestSizeLimit(16384)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> StartExternalLoginAsync()
    {
        var startRequest = await ExternalAuthHttpHelper.ValidateAndReadStartRequestAsync(Request, authOptions.Issuer, googleAuthOptions);

        if (!startRequest.IsSuccess)
        {
            return startRequest.ToActionResult();
        }

        var (transactionId, provider) = startRequest.Value;
        var result = externalAuthService.StartExternalLogin(transactionId, provider);

        if (!result.IsSuccess)
        {
            return result.ToActionResult();
        }

        var authenticationProperties = ExternalAuthHttpHelper.CreateChallengeProperties(result.Value, provider);
        return Challenge(authenticationProperties, provider);
    }

    [AllowAnonymous]
    [HttpGet("external/callback")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status302Found)]
    public async Task<IActionResult> CompleteExternalCallbackAsync([FromQuery] string flow)
    {
        var callback = await ExternalAuthHttpHelper.ReadAndValidateCallbackAsync(HttpContext, flow);

        if (!callback.IsSuccess)
        {
            await ExternalAuthHttpHelper.ClearExternalAuthStateAsync(HttpContext, externalAuthTransactionService, flow: flow);
            return LocalRedirect(ExternalAuthHttpHelper.BuildLoginErrorRedirectUrl(ExternalAuthConstants.FailedError));
        }

        var callbackResult = await externalAuthService.HandleExternalCallbackAsync(callback.Value.TransactionId, callback.Value.Flow, callback.Value.Provider, callback.Value.ProviderKey, callback.Value.Email, callback.Value.EmailVerified, callback.Value.HostedDomain);

        if (callbackResult == ExternalCallbackResult.ReadyToAuthorize)
        {
            return LocalRedirect($"/connect/authorize?resume={callback.Value.Flow}");
        }

        if (callbackResult == ExternalCallbackResult.RegistrationRequired)
        {
            return LocalRedirect($"{AccountUrlHelper.ExternalRegister}?flow={callback.Value.Flow}");
        }

        externalAuthTransactionService.TryRemoveTransaction(callback.Value.TransactionId, callback.Value.Flow);
        await ExternalAuthHttpHelper.ClearExternalAuthStateAsync(HttpContext, externalAuthTransactionService);

        var errorCode = callbackResult == ExternalCallbackResult.InvalidTransaction
            ? ExternalAuthConstants.ExpiredError
            : ExternalAuthConstants.FailedError;

        return LocalRedirect(ExternalAuthHttpHelper.BuildLoginErrorRedirectUrl(errorCode));
    }

    [AllowAnonymous]
    [HttpGet("external/registration")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<ExternalRegistrationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetExternalRegistrationAsync([FromQuery] string flow)
    {
        var transactionId = await ExternalAuthHttpHelper.ReadExternalTransactionIdAsync(HttpContext);
        var result = externalAuthService.GetExternalRegistration(transactionId, flow);

        return result.ToActionResult();
    }

    [AllowAnonymous]
    [HttpPost("external/register")]
    [Consumes("application/json")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<CompleteExternalRegistrationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CompleteExternalRegistrationAsync([FromBody] CompleteExternalRegistrationRequest request)
    {
        var transactionResult = await ExternalAuthHttpHelper.ReadTrustedExternalTransactionIdAsync(HttpContext, authOptions.Issuer);

        if (!transactionResult.IsSuccess)
        {
            return transactionResult.ToActionResult();
        }

        var result = await externalAuthService.CompleteExternalRegistrationAsync(transactionResult.Value, request);
        return result.ToActionResult();
    }

    [AllowAnonymous]
    [HttpGet("confirm-email")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status302Found)]
    public async Task<IActionResult> ConfirmEmailAsync([FromQuery] string userId, [FromQuery] string confirmationCode)
    {
        var result = await registrationService.ConfirmEmailAsync(userId, confirmationCode);
        var confirmationQueryValue = result.IsSuccess ? EmailConfirmationStatus.Confirmed : EmailConfirmationStatus.Invalid;
        return LocalRedirect($"{AccountUrlHelper.Login}?{EmailConfirmationStatus.QueryParameter}={confirmationQueryValue}");
    }

    [AllowAnonymous]
    [HttpPost("resend-confirmation")]
    [Consumes("application/json")]
    [RequestSizeLimit(4096)]
    [ResponseCache(NoStore = true)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> ResendEmailConfirmationAsync([FromBody] ResendEmailConfirmationRequest request)
    {
        var result = await registrationService.ResendEmailConfirmationAsync(request);
        return result.ToActionResult();
    }

    [AllowAnonymous]
    [HttpPost("token")]
    [Consumes("application/x-www-form-urlencoded")]
    [Produces("application/json")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<OAuthErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<OAuthErrorResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> TokenAsync()
    {
        if (!HasValidTokenRequestOrigin())
        {
            return TokenExchangeResult.Failure(OpenIddictConstants.Errors.InvalidRequest, "Invalid request origin.").ToOpenIddictActionResult();
        }

        var result = await tokenService.ExchangeAsync();
        return result.ToOpenIddictActionResult();
    }

    [AllowAnonymous]
    [HttpPost("web/refresh")]
    [Consumes("application/x-www-form-urlencoded")]
    [Produces("application/json")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<OAuthErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<OAuthErrorResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshWebSessionAsync()
    {
        var result = await tokenService.RefreshWebSessionAsync();
        return result.ToOpenIddictActionResult();
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LogoutAsync()
    {
        var result = await authService.LogoutAsync();
        return result.ToActionResult();
    }

    [AllowAnonymous]
    [HttpPost("web/logout")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LogoutWebSessionAsync()
    {
        var result = await LogoutWebSessionFromCookieAsync();
        return result.ToActionResult();
    }

    [HttpDelete("delete-user")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteUserAsync(DeleteUserRequest deleteUserRequest)
    {
        var result = await authService.DeleteUserAsync(deleteUserRequest);
        return result.ToActionResult();
    }

    private async Task<ApplicationResult<NoValueResult>> LogoutWebSessionFromCookieAsync()
    {
        if (!WebSessionHttpHelper.HasTrustedOrigin(Request, authOptions.Issuer))
        {
            return ResultHelper.Forbidden("Invalid request origin.");
        }

        var sessionId = WebSessionHttpHelper.GetSessionId(Request);
        var result = await webSessionService.LogoutWebSessionAsync(sessionId);

        if (result.IsSuccess)
        {
            WebSessionHttpHelper.DeleteSessionCookie(Response);
        }

        return result;
    }

    private bool HasValidTokenRequestOrigin()
    {
        var request = HttpContext.GetOpenIddictServerRequest();

        if (request?.ClientId != AuthConstants.WebClientId)
        {
            return true;
        }

        return WebSessionHttpHelper.HasTrustedOrigin(Request, authOptions.Issuer);
    }
}
