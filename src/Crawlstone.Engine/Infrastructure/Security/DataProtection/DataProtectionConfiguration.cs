using System.Security.Cryptography.X509Certificates;
using Crawlstone.Engine.Infrastructure.Options;
using Marten;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

public static class DataProtectionConfiguration
{
    // Fixed, so every deploy reads the same keys whatever its content root
    private const string ApplicationName = "Crawlstone";

    /// <summary>
    /// Adds the keys for session cookies, antiforgery and the secrets entered in the dashboard.
    /// </summary>
    public static IServiceCollection AddCrawlstoneDataProtection(
        this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration
            .GetSection(KeyProtectionOptions.Section)
            .Get<KeyProtectionOptions>() ?? new KeyProtectionOptions();

        services.AddOptionsWithFluentValidation<KeyProtectionOptions>(KeyProtectionOptions.Section);

        // Ahead of the features, whose settings are the first to use the ring
        services.AddHostedService<KeyRingRotation>();

        var dataProtection = services
            .AddDataProtection()
            .SetApplicationName(ApplicationName);

        ProtectKeys(dataProtection, settings);

        services
            .AddOptions<KeyManagementOptions>()
            .Configure<IDocumentStore>((options, store) => options.XmlRepository = new MartenXmlRepository(store));

        if (settings.FindCurrentKey() is { } key)
        {
            services.Configure<KeyManagementOptions>(options =>
                options.XmlEncryptor = new EncryptionKeyXmlEncryptor(key));
        }

        services.ConfigureMarten(options => options.Schema.For<DataProtectionKey>());

        return services;
    }

    // Data Protection takes its certificates as it is set up; the startup validation names one that does not open
    private static void ProtectKeys(IDataProtectionBuilder dataProtection, KeyProtectionOptions settings)
    {
        // A key takes the place of the certificate, which then only decrypts what it encrypted
        var current = settings.FindCurrentKey() is null
            ? CurrentOf(settings)
            : null;

        if (current is not null) dataProtection.ProtectKeysWithCertificate(current);

        dataProtection.UnprotectKeysWithAnyCertificate([.. AllOf(settings)]);
    }

    // It encrypts each new key and decrypts the keys it encrypted
    private static X509Certificate2? CurrentOf(KeyProtectionOptions settings) =>
        settings.FindCurrent() is { } certificate
            ? OpenedOrNull(certificate)
            : null;

    // They decrypt the keys they encrypted before a rotation; Linux has no certificate store to find them in
    private static IEnumerable<X509Certificate2> AllOf(KeyProtectionOptions settings) =>
        settings
            .Certificates()
            .Select(entry => OpenedOrNull(entry.Certificate))
            .OfType<X509Certificate2>();

    private static X509Certificate2? OpenedOrNull(KeyCertificate keyCertificate) =>
        keyCertificate.TryOpen(out var certificate, out _)
            ? certificate
            : null;
}
