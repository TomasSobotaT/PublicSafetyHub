using Microsoft.AspNetCore.Components.Authorization;
using PublicSafetyHub.Blazor.Services;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.BuilderExtensions;

public static class AuthServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public void AddAuthRegistration()
        {
            services.AddScoped<IAuthService, AuthService>();
            services.AddAuthorizationCore();
            services.AddScoped<AuthenticationStateProvider, WebAuthenticationStateService>();
            services.AddCascadingAuthenticationState();
        }
    }
}
