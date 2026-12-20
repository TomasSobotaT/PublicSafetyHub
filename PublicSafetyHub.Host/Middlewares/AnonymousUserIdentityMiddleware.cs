using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using PublicSafetyHub.Host.Auth;
using PublicSafetyHub.Models.Users;

namespace PublicSafetyHub.Host.Middlewares;

public sealed class AnonymousUserIdentityMiddleware(RequestDelegate next, IDataProtectionProvider dataProtectionProvider, IWebHostEnvironment environment)
{
    private const string CookieName = "PublicSafetyHub.AnonymousUser";
    private static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(90);
    private readonly ITimeLimitedDataProtector protector = dataProtectionProvider
        .CreateProtector("PublicSafetyHub.AnonymousUser.v1")
        .ToTimeLimitedDataProtector();

    public Task InvokeAsync(HttpContext context)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<AnonymousUserIdentityAttribute>() is null)
        {
            return next(context);
        }

        context.Response.Headers.CacheControl = "no-store";

        if (context.User.Identity?.IsAuthenticated == true)
        {
            return next(context);
        }

        var userId = ReadAnonymousUserId(context.Request);

        if (!userId.HasValue)
        {
            userId = Guid.NewGuid();

            context.Response.Cookies.Append(CookieName, protector.Protect(userId.Value.ToString("N"), CookieLifetime), new CookieOptions
            {
                HttpOnly = true,
                Secure = !environment.IsDevelopment() || context.Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path = "/api",
                MaxAge = CookieLifetime
            });
        }

        context.Features.Set(new AnonymousUserIdentity(userId.Value));
        return next(context);
    }

    private Guid? ReadAnonymousUserId(HttpRequest request)
    {
        if (!request.Cookies.TryGetValue(CookieName, out var cookie))
        {
            return null;
        }

        try
        {
            var value = protector.Unprotect(cookie);
            return Guid.TryParseExact(value, "N", out var userId) && userId != Guid.Empty ? userId : null;
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException)
        {
            return null;
        }
    }
}
