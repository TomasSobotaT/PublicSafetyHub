using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace PublicSafetyHub.Test.Integration.BuilderExtensions;

public static class AuthBuilderExtension
{
    private static readonly string TestSigningPrivateKey = CreateTestSigningPrivateKey();
    private static readonly string TestEncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    extension(IWebHostBuilder builder)
    {
        public void AddTestingAuthKeys()
        {
            builder.UseSetting("AuthOptions:SigningPrivateKey", TestSigningPrivateKey);
            builder.UseSetting("AuthOptions:EncryptionKey", TestEncryptionKey);

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["AuthOptions:SigningPrivateKey"] = TestSigningPrivateKey,
                    ["AuthOptions:EncryptionKey"] = TestEncryptionKey
                });
            });
        }
    }

    private static string CreateTestSigningPrivateKey()
    {
        using var rsa = RSA.Create(2048);
        return rsa.ExportPkcs8PrivateKeyPem();
    }
}
