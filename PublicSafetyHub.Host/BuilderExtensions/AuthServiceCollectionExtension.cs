using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Constants;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Helpers;
using PublicSafetyHub.Data.Context;
using PublicSafetyHub.Host.Auth;
using PublicSafetyHub.Host.Middlewares;
using PublicSafetyHub.Localization.Server.Auth;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class AuthServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public void AddAuthRegistration(IConfiguration configuration)
        {
            services.AddIdentityConfiguration();
            services.AddAuthenticationConfiguration();
            services.AddGoogleOpenIdConnect(configuration);
            services.AddFacebookOAuth(configuration);
            services.AddOpenIddictConfiguration();

            services.AddSingleton<IAuthTransactionService, AuthTransactionService>();
            services.AddSingleton<IAuthExternalTransactionService, AuthExternalTransactionService>();
            services.TryAddScoped<IExternalAuthHttpHelper, ExternalAuthHttpHelper>();
            services.AddTransient<AuthorizationLoginMiddleware>();

            services.AddAuthRateLimiter();
        }

        private void AddIdentityConfiguration()
        {
            services.AddIdentityCore<UserEntity>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole<int>>()
            .AddErrorDescriber<LocalizedIdentityErrorDescriber>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddEntityFrameworkStores<PublicSafetyHubDbContext>();
        }

        private void AddAuthenticationConfiguration()
        {
            var authenticationBuilder = services.AddAuthentication(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

            services.AddAuthorization(options => options.AddPolicy("ApiAccess", policy =>
            {
                policy.AddAuthenticationSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
                policy.RequireAssertion(context => context.User.HasScope(AuthConstants.ApiScope));
            }));

            authenticationBuilder.AddExternalIdentityCookie();
        }

        private void AddGoogleOpenIdConnect(IConfiguration configuration)
        {
            var googleOptions = configuration.GetSection(nameof(GoogleAuthOptions)).Get<GoogleAuthOptions>() ?? new();
            services.AddSingleton<IGoogleAuthOptions>(googleOptions);

            if (string.IsNullOrWhiteSpace(googleOptions.ClientId) || string.IsNullOrWhiteSpace(googleOptions.ClientSecret))
            {
                return;
            }

            services.TryAddScoped<OpenIdConnectEvents>(provider =>
                provider.GetRequiredService<IExternalAuthHttpHelper>().CreateGoogleEvents());

            services.AddAuthentication()
                .AddOpenIdConnect(ExternalAuthProviders.Google, options =>
                {
                    options.Authority = "https://accounts.google.com";
                    options.CallbackPath = "/signin-google";
                    options.ClientId = googleOptions.ClientId;
                    options.ClientSecret = googleOptions.ClientSecret;
                    options.ResponseType = OpenIdConnectResponseType.Code;
                    options.ResponseMode = OpenIdConnectResponseMode.Query;
                    options.UsePkce = true;
                    options.MapInboundClaims = false;
                    options.SignInScheme = IdentityConstants.ExternalScheme;
                    options.SaveTokens = false;
                    options.Scope.Clear();
                    options.Scope.Add("openid");
                    options.Scope.Add("email");
                    options.EventsType = typeof(OpenIdConnectEvents);
                });
        }

        private void AddFacebookOAuth(IConfiguration configuration)
        {
            var facebookOptions = configuration.GetSection(nameof(FacebookAuthOptions)).Get<FacebookAuthOptions>() ?? new();

            if (string.IsNullOrWhiteSpace(facebookOptions.AppId) || string.IsNullOrWhiteSpace(facebookOptions.AppSecret))
            {
                return;
            }

            services.TryAddScoped<OAuthEvents>(provider =>
                provider.GetRequiredService<IExternalAuthHttpHelper>().CreateFacebookEvents());

            services.AddAuthentication()
                .AddFacebook(ExternalAuthProviders.Facebook, options =>
                {
                    options.CallbackPath = "/signin-facebook";
                    options.AppId = facebookOptions.AppId;
                    options.AppSecret = facebookOptions.AppSecret;
                    options.SignInScheme = IdentityConstants.ExternalScheme;
                    options.SaveTokens = false;
                    options.Scope.Add("email");
                    options.Fields.Add("email");
                    options.EventsType = typeof(OAuthEvents);
                });
        }

        private void AddOpenIddictConfiguration()
        {
            services.AddOpenIddict()
                .AddServer(options =>
                {
                    options.SetTokenEndpointUris("/api/v1/auth/token", "/api/v1.0/auth/token", WebSessionHttpHelper.RefreshPath, WebSessionHttpHelper.VersionedRefreshPath);
                    options.SetAuthorizationEndpointUris("/connect/authorize");
                    options.AllowAuthorizationCodeFlow().AllowRefreshTokenFlow();
                    options.RequireProofKeyForCodeExchange();
                    options.Configure(serverOptions =>
                    {
                        serverOptions.CodeChallengeMethods.Clear();
                        serverOptions.CodeChallengeMethods.Add(OpenIddictConstants.CodeChallengeMethods.Sha256);
                    });
                    options.SetRefreshTokenReuseLeeway(TimeSpan.Zero);
                    options.RegisterScopes(AuthConstants.ApiScope, OpenIddictConstants.Scopes.OpenId, OpenIddictConstants.Scopes.Roles, OpenIddictConstants.Scopes.OfflineAccess);
                    options.DisableAccessTokenEncryption();
                    options.AddEventHandler(WebSessionHandler.Descriptor);
                    options.AddEventHandler(WebSessionHandler.ResponseDescriptor);
                    options.AddEventHandler(WebSessionRefreshRequestHandler.Descriptor);
                    options.UseAspNetCore().EnableAuthorizationEndpointPassthrough().EnableTokenEndpointPassthrough();
                })
                .AddValidation(options =>
                {
                    options.UseLocalServer();
                    options.UseAspNetCore()
                        .DisableAccessTokenExtractionFromBodyForm()
                        .DisableAccessTokenExtractionFromQueryString();
                    options.AddAudiences(AuthConstants.ApiResource);
                    options.EnableTokenEntryValidation();
                    options.EnableAuthorizationEntryValidation();
                });

            services.AddOptions<OpenIddict.Server.OpenIddictServerOptions>()
                .Configure<IAuthOptions>((serverOptions, authOptions) =>
                {
                    AuthConfigurationHelper.Validate(authOptions);

                    if (authOptions.AccessTokenMinutes is <= 0 or > 60 || authOptions.RefreshTokenDays is <= 0 or > 90)
                    {
                        throw new InvalidOperationException("Invalid token lifetime.");
                    }

                    if (string.IsNullOrWhiteSpace(authOptions.SigningPrivateKey) || string.IsNullOrWhiteSpace(authOptions.EncryptionKey))
                    {
                        throw new InvalidOperationException("Configure AuthOptions:SigningPrivateKey and AuthOptions:EncryptionKey.");
                    }

                    RsaSecurityKey signingKey;
                    byte[] encryptionKeyBytes;

                    try
                    {
                        using var rsa = RSA.Create();
                        rsa.ImportFromPem(authOptions.SigningPrivateKey);
                        signingKey = new RsaSecurityKey(rsa.ExportParameters(includePrivateParameters: true));
                        encryptionKeyBytes = Convert.FromBase64String(authOptions.EncryptionKey);
                    }
                    catch (Exception exception) when (exception is ArgumentException or CryptographicException or FormatException)
                    {
                        throw new InvalidOperationException("AuthOptions:SigningPrivateKey must be a PEM RSA private key and AuthOptions:EncryptionKey must be Base64 encoded.", exception);
                    }

                    if (signingKey.KeySize < 2048 || encryptionKeyBytes.Length != 32)
                    {
                        throw new InvalidOperationException("AuthOptions:SigningPrivateKey must contain at least 2048 bits and AuthOptions:EncryptionKey must contain exactly 32 bytes.");
                    }

                    serverOptions.SigningCredentials.Add(new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha256));
                    serverOptions.EncryptionCredentials.Add(new EncryptingCredentials(new SymmetricSecurityKey(encryptionKeyBytes), SecurityAlgorithms.Aes256KW, SecurityAlgorithms.Aes256CbcHmacSha512));
                    serverOptions.Issuer = new Uri(authOptions.Issuer);
                    serverOptions.AccessTokenLifetime = TimeSpan.FromMinutes(authOptions.AccessTokenMinutes);
                    serverOptions.RefreshTokenLifetime = TimeSpan.FromDays(authOptions.RefreshTokenDays);
                });
        }

        private void AddAuthRateLimiter()
        {
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy("Auth", context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 30,
                        Window = TimeSpan.FromMinutes(1),
                        AutoReplenishment = true,
                        QueueLimit = 0
                    }));
                options.OnRejected = async (context, _) =>
                {
                    context.HttpContext.Response.Headers.CacheControl = "no-store";

                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds)
                            .ToString(System.Globalization.CultureInfo.InvariantCulture);
                    }

                    var externalAuthHttpHelper = context.HttpContext.RequestServices.GetRequiredService<IExternalAuthHttpHelper>();

                    if (externalAuthHttpHelper.ShouldRedirectToLoginOnExternalStartError(context.HttpContext.Request))
                    {
                        context.HttpContext.Response.Redirect(externalAuthHttpHelper.BuildLoginErrorRedirectUrl(ExternalAuthConstants.FailedError));
                        return;
                    }

                    var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<AuthMessages>>();
                    await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = localizer["Authorization_TooManyRequests"]
                    }, options: null, contentType: "application/problem+json");
                };
            });
        }
    }

    extension(AuthenticationBuilder authenticationBuilder)
    {
        private void AddExternalIdentityCookie()
        {
            authenticationBuilder.AddExternalCookie()
                .Configure(options =>
                {
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.Path = "/";
                    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
                    options.SlidingExpiration = false;
                });
        }
    }
}
