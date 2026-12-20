using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace PublicSafetyHub.Base.Extensions;

public static class ServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public OptionsBuilder<TConfiguration> AddConfiguration<TInterface, TConfiguration>(
            IConfiguration configuration,
            bool? validate = null,
            Action<TConfiguration> validateConfiguration = null,
            string sectionName = null,
            bool validateOnStart = true,
            bool validateDataAnnotations = true)
            where TInterface : class
            where TConfiguration : class, TInterface
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            var section = configuration.GetRequiredSection(sectionName ?? typeof(TConfiguration).Name);

            var optionsBuilder = services
                .AddOptions<TConfiguration>()
                .Bind(section);

            if (validate ?? validateDataAnnotations)
            {
                optionsBuilder.ValidateDataAnnotations();
            }

            if (validateConfiguration is not null && validate is not false)
            {
                optionsBuilder.Validate(options =>
                {
                    validateConfiguration(options);
                    return true;
                });
            }

            if (validate ?? validateOnStart)
            {
                optionsBuilder.ValidateOnStart();
            }

            services.AddSingleton<TInterface>(provider => provider.GetRequiredService<IOptions<TConfiguration>>().Value);

            return optionsBuilder;
        }
    }
}