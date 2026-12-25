using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.Extensions.Primitives;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Host.Auth;

namespace PublicSafetyHub.Host.Middlewares;

public sealed class AuthorizationLoginMiddleware(IAuthTransactionService authTransactions, IExternalAuthTransactionService externalAuthTransactions, IAuthOptions authOptions) : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;

        if (!string.Equals(request.Path.Value?.TrimEnd('/'), "/connect/authorize", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers.Pragma = "no-cache";
        context.Response.Headers.ContentSecurityPolicy = "frame-ancestors 'none'; base-uri 'none'";
        context.Response.Headers.XFrameOptions = "DENY";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";

        var issuerOrigin = new Uri(authOptions.Issuer).GetLeftPart(UriPartial.Authority);
        var requestOrigin = $"{request.Scheme}://{request.Host}";

        if (!request.IsHttps || !string.Equals(requestOrigin, issuerOrigin, StringComparison.Ordinal))
        {
            await RejectAsync(context, ResultHelper.Validation("Invalid authorization request."));
            return;
        }

        if (!HttpMethods.IsPost(request.Method))
        {
            if (HttpMethods.IsGet(request.Method) && request.Query.ContainsKey("resume"))
            {
                await HandleExternalResumeAsync(context, next);
                return;
            }

            await next(context);
            return;
        }

        var origin = request.Headers.Origin;

        if (origin.Count != 1 || !string.Equals(origin[0], issuerOrigin, StringComparison.Ordinal))
        {
            await RejectAsync(context, ResultHelper.Forbidden("Invalid request origin."));
            return;
        }

        if (!IsValidAuthorizationPostRequest(request))
        {
            await RejectAsync(context, ResultHelper.Validation("Invalid authorization request."));
            return;
        }

        var bodyLimit = context.Features.Get<IHttpMaxRequestBodySizeFeature>();

        if (bodyLimit is { IsReadOnly: false })
        {
            bodyLimit.MaxRequestBodySize = 16384;
        }

        IFormCollection form;

        try
        {
            form = await request.ReadFormAsync();
        }
        catch (Exception exception) when (exception is InvalidDataException or BadHttpRequestException)
        {
            await RejectAsync(context, ResultHelper.Validation("Invalid authorization request."));
            return;
        }

        if (form.Files.Count != 0 || form.Any(field => field.Value.Count != 1) || !HasExpectedFields(form) || !authTransactions.TryConsumeTransaction(form["transaction_id"].ToString(), out var originalRequest))
        {
            await RejectAsync(context, ResultHelper.Validation("Invalid or expired authorization transaction. Start authorization again."));
            return;
        }

        var submission = new AuthorizationLoginSubmission(form["intent"].ToString(), form["email"].ToString(), form["password"].ToString(), form["confirm_password"].ToString());
        context.Items[typeof(AuthorizationLoginSubmission)] = submission;
        request.Form = new FormCollection(originalRequest.GetParameters().ToDictionary(parameter => parameter.Key, parameter => (StringValues)parameter.Value, StringComparer.Ordinal));

        try
        {
            await next(context);
        }
        finally
        {
            context.Items.Remove(typeof(AuthorizationLoginSubmission));
        }
    }

    private async Task HandleExternalResumeAsync(HttpContext context, RequestDelegate next)
    {
        var query = context.Request.Query;

        if (query.Count != 1 || query["resume"].Count != 1)
        {
            await context.SignOutAsync(IdentityConstants.ExternalScheme);
            context.Response.Redirect(ExternalAuthHttpHelper.BuildLoginErrorRedirectUrl(ExternalAuthConstants.ExpiredError));
            return;
        }

        var flow = query["resume"].ToString();
        var authResult = await context.AuthenticateAsync(IdentityConstants.ExternalScheme);
        string transactionId = null;

        if (authResult.Succeeded && authResult.Properties?.Items is not null)
        {
            authResult.Properties.Items.TryGetValue(ExternalAuthConstants.TransactionIdProperty, out transactionId);
        }

        await context.SignOutAsync(IdentityConstants.ExternalScheme);

        if (!externalAuthTransactions.TryConsumeReadyAuthorization(transactionId, flow, out var originalRequest, out var userId, out var securityStamp, out var provider))
        {
            context.Response.Redirect(ExternalAuthHttpHelper.BuildLoginErrorRedirectUrl(ExternalAuthConstants.ExpiredError));
            return;
        }

        var restoredQuery = originalRequest.GetParameters().Select(parameter => new KeyValuePair<string, string>(parameter.Key, parameter.Value.ToString()));
        context.Request.QueryString = QueryString.Create(restoredQuery);

        context.Items[typeof(ExternalAuthorizationResult)] = new ExternalAuthorizationResult
        {
            UserId = userId,
            SecurityStamp = securityStamp,
            Provider = provider
        };

        try
        {
            await next(context);
        }
        finally
        {
            context.Items.Remove(typeof(ExternalAuthorizationResult));
        }
    }

    private static bool IsValidAuthorizationPostRequest(HttpRequest request)
    {
        var contentType = request.ContentType?.Split(';')[0].Trim();
        var isFormUrlEncoded = string.Equals(contentType, "application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase);

        var isWithinBodyLimit = !request.ContentLength.HasValue || request.ContentLength.Value <= 16384;

        return isFormUrlEncoded && !request.QueryString.HasValue && isWithinBodyLimit;
    }

    private static bool HasExpectedFields(IFormCollection form)
    {
        string[] expectedFields = form["intent"].ToString() switch
        {
            "login" => ["transaction_id", "intent", "email", "password"],
            "register" => ["transaction_id", "intent", "email", "password", "confirm_password"],
            _ => []
        };

        return expectedFields.Length != 0 && new HashSet<string>(form.Keys, StringComparer.Ordinal).SetEquals(expectedFields);
    }

    private static Task RejectAsync(HttpContext context, ApplicationError error)
    {
        ApplicationResult<NoValueResult> result = error;
        return result.ToActionResult().ExecuteResultAsync(new ActionContext(context, context.GetRouteData(), new ActionDescriptor()));
    }
}
