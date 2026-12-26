using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using DataProtectionOptions = PublicSafetyHub.Core.Configurations.DataProtectionOptions;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class DataProtectionServiceCollectionExtension
{
    extension(IServiceCollection services)
    {
        public void AddDataProtectionRegistration(IConfiguration configuration, IWebHostEnvironment environment)
        {
            var dataProtection = services.AddDataProtection();

            if (!environment.IsProduction() || EF.IsDesignTime)
            {
                return;
            }

            var dataProtectionOptions = configuration.GetSection("DataProtection").Get<DataProtectionOptions>() ?? new();
            var password = dataProtectionOptions.CertificatePassword;

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("Configure DataProtection:CertificatePassword in production.");
            }

            var privatePath = Path.Combine(environment.ContentRootPath, "..", "private");
            var certificatePath = Path.Combine(privatePath, "certs", "dataprotection.pfx");
            var certificate = X509CertificateLoader.LoadPkcs12FromFile(certificatePath, password, X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.EphemeralKeySet);

            using var privateKey = certificate.GetRSAPrivateKey();

            if (privateKey is null)
            {
                certificate.Dispose();
                throw new InvalidOperationException("The Data Protection certificate must contain an RSA private key.");
            }

            dataProtection.SetApplicationName("PublicSafetyHub")
                .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(privatePath, "keys")))
                .ProtectKeysWithCertificate(certificate);
        }
    }
}
