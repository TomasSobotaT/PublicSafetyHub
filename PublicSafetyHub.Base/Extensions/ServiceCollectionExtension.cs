using System.Collections;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace PublicSafetyHub.Base.Extensions;

public static class ServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddConfiguration<TInterface, TConfiguration>(IConfiguration configuration, bool validate = true, Action<TConfiguration> validateConfiguration = null, string sectionName = null)
            where TInterface : class
            where TConfiguration : class, TInterface
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            var configurationSectionName = sectionName ?? typeof(TConfiguration).Name ?? throw new InvalidOperationException("Configuration section name could not be determined.");
            var configurationSection = configuration.GetRequiredSection(configurationSectionName);
            var configurationOptions = configurationSection.Get<TConfiguration>() ?? throw new InvalidOperationException($"Configuration section '{configurationSectionName}' could not be bound to '{typeof(TConfiguration).FullName}'.");

            if (validate)
            {
                var configurationValuesToValidate = new Queue<(object Value, string ConfigurationPath)>();
                var validatedObjects = new HashSet<object>(ReferenceEqualityComparer.Instance);
                configurationValuesToValidate.Enqueue((configurationOptions, configurationSectionName));

                while (configurationValuesToValidate.TryDequeue(out var configurationValue))
                {
                    if (configurationValue.Value is null || configurationValue.Value is string stringValue && string.IsNullOrWhiteSpace(stringValue))
                    {
                        throw new InvalidOperationException($"Configuration value '{configurationValue.ConfigurationPath}' is required.");
                    }

                    if (configurationValue.Value is string || configurationValue.Value.GetType().IsValueType || !validatedObjects.Add(configurationValue.Value))
                    {
                        continue;
                    }

                    if (configurationValue.Value is IEnumerable collectionValues)
                    {
                        var collectionIndex = 0;

                        foreach (var collectionValue in collectionValues)
                        {
                            configurationValuesToValidate.Enqueue((collectionValue, $"{configurationValue.ConfigurationPath}:{collectionIndex++}"));
                        }

                        continue;
                    }

                    foreach (var configurationProperty in configurationValue.Value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
                    {
                        if (configurationProperty.GetMethod?.IsPublic == true && configurationProperty.GetIndexParameters().Length == 0)
                        {
                            configurationValuesToValidate.Enqueue((configurationProperty.GetValue(configurationValue.Value), $"{configurationValue.ConfigurationPath}:{configurationProperty.Name}"));
                        }
                    }
                }

                validateConfiguration?.Invoke(configurationOptions);
            }

            services.AddSingleton<TInterface>(configurationOptions);

            return services;
        }
    }
}
