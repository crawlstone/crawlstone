using System.Security.Cryptography.X509Certificates;
using Marten;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.DataProtection;

public static class DataProtectionRegistration
{
    // Fixed, so every deploy reads the same keys whatever its content root
    private const string ApplicationName = "Crawlstone";

    extension(IServiceCollection services)
    {
        // Keys for the session cookie and antiforgery, and for the secrets entered in the dashboard
        public IServiceCollection AddCrawlstoneDataProtection(IConfiguration configuration)
        {
            var section = configuration.GetSection(KeyProtectionOptions.Section);
            var settings = section.Get<KeyProtectionOptions>() ?? new KeyProtectionOptions();

            services.AddSingleton<IValidateOptions<KeyProtectionOptions>, KeyProtectionValidation>();
            services
                .AddOptions<KeyProtectionOptions>()
                .Bind(section)
                .ValidateOnStart();

            // Ahead of the features, whose settings are the first to use the ring
            services.AddHostedService<KeyRingRotation>();

            var dataProtection = services
                .AddDataProtection()
                .SetApplicationName(ApplicationName);

            ProtectKeys(dataProtection, settings);

            services
                .AddOptions<KeyManagementOptions>()
                .Configure<IDocumentStore>((options, store) => options.XmlRepository = new MartenXmlRepository(store));

            services.ConfigureMarten(options => options.Schema.For<DataProtectionKey>());

            return services;
        }
    }

    // Data Protection takes its certificates as it is set up; the startup validation names one that does not open
    private static void ProtectKeys(IDataProtectionBuilder dataProtection, KeyProtectionOptions settings)
    {
        var current = CurrentOf(settings);
        if (current is not null) dataProtection.ProtectKeysWithCertificate(current);

        dataProtection.UnprotectKeysWithAnyCertificate([.. PreviousOf(settings)]);
    }

    // It encrypts each new key and decrypts the keys it encrypted
    private static X509Certificate2? CurrentOf(KeyProtectionOptions settings) =>
        settings.HasCertificate
            ? OpenedOrNull(settings.Certificate!)
            : null;

    // They decrypt the keys they encrypted before a rotation; Linux has no certificate store to find them in
    private static IEnumerable<X509Certificate2> PreviousOf(KeyProtectionOptions settings) =>
        settings.PreviousCertificates
            .Select(OpenedOrNull)
            .OfType<X509Certificate2>();

    private static X509Certificate2? OpenedOrNull(KeyCertificate keyCertificate) =>
        keyCertificate.TryOpen(out var certificate, out _)
            ? certificate
            : null;
}
