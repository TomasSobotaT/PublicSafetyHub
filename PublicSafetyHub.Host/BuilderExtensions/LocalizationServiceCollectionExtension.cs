using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class LocalizationServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public void AddLocalizationRegistration()
        {
            var formattingCulture = CultureInfo.CurrentCulture;
            var czech = CultureInfo.GetCultureInfo("cs-CZ");
            var english = CultureInfo.GetCultureInfo("en-GB");

            services.AddLocalization();

            services.Configure<RequestLocalizationOptions>(options =>
            {
                options.DefaultRequestCulture = new RequestCulture(formattingCulture, czech);
                options.SupportedCultures = [formattingCulture];
                options.SupportedUICultures = [czech, english];
                options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
            });
        }
    }
}
