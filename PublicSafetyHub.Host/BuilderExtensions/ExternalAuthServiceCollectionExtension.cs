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

        private void AddMicrosoftOAuth(IConfiguration configuration)
        {
            var microsoftOptions = configuration.GetSection(nameof(MicrosoftAuthOptions)).Get<MicrosoftAuthOptions>() ?? new();

            if (string.IsNullOrWhiteSpace(microsoftOptions.ClientId) || string.IsNullOrWhiteSpace(microsoftOptions.ClientSecret))
            {
                return;
            }

            services.TryAddScoped<OAuthEvents>(provider =>
                provider.GetRequiredService<IExternalAuthHttpHelper>().CreateFacebookEvents());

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

            services.TryAddScoped<OAuthEvents>(provider =>
                provider.GetRequiredService<IExternalAuthHttpHelper>().CreateFacebookEvents());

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
    }
}
