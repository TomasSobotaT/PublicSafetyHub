using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Constants;
using PublicSafetyHub.Host.Auth;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class ExternalAuthServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public void AddExternalAuthProviders(IConfiguration configuration)
        {
            services.AddGoogleOpenIdConnect(configuration);
            services.AddMicrosoftOAuth(configuration);
            services.AddGitHubOAuth(configuration);
            services.AddFacebookOAuth(configuration);
            services.AddSeznamOAuth(configuration);
        }

        private void AddGoogleOpenIdConnect(IConfiguration configuration)
        {
            var googleOptions = configuration.GetSection(nameof(GoogleAuthOptions)).Get<GoogleAuthOptions>() ?? new();
            services.AddSingleton<IGoogleAuthOptions>(googleOptions);

            if (string.IsNullOrWhiteSpace(googleOptions.ClientId) || string.IsNullOrWhiteSpace(googleOptions.ClientSecret))
            {
                return;
            }

            services.TryAddScoped<OpenIdConnectEvents>(provider => provider.GetRequiredService<IExternalAuthHttpHelper>().CreateGoogleEvents());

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

        private void AddMicrosoftOAuth(IConfiguration configuration)
        {
            var microsoftOptions = configuration.GetSection(nameof(MicrosoftAuthOptions)).Get<MicrosoftAuthOptions>() ?? new();

            if (string.IsNullOrWhiteSpace(microsoftOptions.ClientId) || string.IsNullOrWhiteSpace(microsoftOptions.ClientSecret))
            {
                return;
            }

            services.TryAddScoped<OAuthEvents>(provider => provider.GetRequiredService<IExternalAuthHttpHelper>().CreateFacebookEvents());

            services.AddAuthentication()
                .AddMicrosoftAccount(ExternalAuthProviders.Microsoft, options =>
                {
                    options.CallbackPath = "/signin-microsoft";
                    options.ClientId = microsoftOptions.ClientId;
                    options.ClientSecret = microsoftOptions.ClientSecret;
                    options.SignInScheme = IdentityConstants.ExternalScheme;
                    options.SaveTokens = false;
                    options.EventsType = typeof(OAuthEvents);
                });
        }

        private void AddGitHubOAuth(IConfiguration configuration)
        {
            var gitHubOptions = configuration.GetSection(nameof(GitHubAuthOptions)).Get<GitHubAuthOptions>() ?? new();

            if (string.IsNullOrWhiteSpace(gitHubOptions.ClientId) || string.IsNullOrWhiteSpace(gitHubOptions.ClientSecret))
            {
                return;
            }

            services.TryAddScoped<OAuthEvents>(provider => provider.GetRequiredService<IExternalAuthHttpHelper>().CreateFacebookEvents());

            services.AddAuthentication()
                .AddGitHub(ExternalAuthProviders.GitHub, options =>
                {
                    options.CallbackPath = "/signin-github";
                    options.ClientId = gitHubOptions.ClientId;
                    options.ClientSecret = gitHubOptions.ClientSecret;
                    options.SignInScheme = IdentityConstants.ExternalScheme;
                    options.SaveTokens = false;
                    options.Scope.Add("user:email");
                    options.EventsType = typeof(OAuthEvents);
                });
        }

        private void AddFacebookOAuth(IConfiguration configuration)
        {
            var facebookOptions = configuration.GetSection(nameof(FacebookAuthOptions)).Get<FacebookAuthOptions>() ?? new();

            if (string.IsNullOrWhiteSpace(facebookOptions.AppId) || string.IsNullOrWhiteSpace(facebookOptions.AppSecret))
            {
                return;
            }

            services.TryAddScoped<OAuthEvents>(provider => provider.GetRequiredService<IExternalAuthHttpHelper>().CreateFacebookEvents());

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

        private void AddSeznamOAuth(IConfiguration configuration)
        {
            var seznamOptions = configuration.GetSection(nameof(SeznamAuthOptions)).Get<SeznamAuthOptions>() ?? new();
            services.AddSingleton<ISeznamAuthOptions>(seznamOptions);

            if (string.IsNullOrWhiteSpace(seznamOptions.ClientId) || string.IsNullOrWhiteSpace(seznamOptions.ClientSecret))
            {
                return;
            }

            services.AddAuthentication()
                .AddOAuth(ExternalAuthProviders.Seznam, options =>
                {
                    options.CallbackPath = "/signin-seznam";
                    options.ClientId = seznamOptions.ClientId;
                    options.ClientSecret = seznamOptions.ClientSecret;
                    options.AuthorizationEndpoint = "https://login.seznam.cz/api/v1/oauth/auth";
                    options.TokenEndpoint = "https://login.seznam.cz/api/v1/oauth/token";
                    options.UserInformationEndpoint = "https://login.seznam.cz/api/v1/user";
                    options.UsePkce = true;
                    options.SignInScheme = IdentityConstants.ExternalScheme;
                    options.SaveTokens = false;
                    options.Scope.Clear();
                    options.Scope.Add("identity");
                    options.ClaimActions.MapCustomJson(ClaimTypes.NameIdentifier, user => user.TryGetProperty("oauth_user_id", out var id) ? id.ToString() : null);
                    options.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
                    options.Events = new OAuthEvents
                    {
                        OnCreatingTicket = async context =>
                        {
                            using var request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint);
                            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.AccessToken);

                            using var response = await context.Backchannel.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                            response.EnsureSuccessStatusCode();

                            using var user = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                            context.RunClaimActions(user.RootElement);
                        },
                        OnTicketReceived = context => context.HttpContext.RequestServices
                            .GetRequiredService<IExternalAuthHttpHelper>()
                            .CreateFacebookEvents()
                            .OnTicketReceived(context),
                        OnAccessDenied = context => context.HttpContext.RequestServices
                            .GetRequiredService<IExternalAuthHttpHelper>()
                            .CreateFacebookEvents()
                            .OnAccessDenied(context),
                        OnRemoteFailure = context => context.HttpContext.RequestServices
                            .GetRequiredService<IExternalAuthHttpHelper>()
                            .CreateFacebookEvents()
                            .OnRemoteFailure(context)
                    };
                });
        }
    }
}
