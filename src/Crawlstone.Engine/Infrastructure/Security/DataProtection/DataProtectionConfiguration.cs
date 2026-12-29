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

        services
            .AddDataProtection()
            .SetApplicationName(ApplicationName);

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
}
