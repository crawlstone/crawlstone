using Flint.Features.Audit;
using JasperFx.Events.Projections;
using Marten;
using Marten.Schema;

namespace Flint.Features.ApiKeys;

public static class ApiKeysRegistration
{
    extension(IServiceCollection services)
    {
        // The keys and what the audit log tells of them
        public IServiceCollection AddApiKeys()
        {
            services.AddSingleton<ApiKeyStorage>();
            services.AddSingleton<ApiKeyAdministration>();
            services.AddAuditSource<ApiKeysAuditSource>();
            services.ConfigureMarten(Configure);

            return services;
        }
    }

    private static void Configure(StoreOptions options)
    {
        options.Projections.Add(new ApiKeyProjection(), ProjectionLifecycle.Inline);
        options.Schema
            .For<ApiKey>()
            .UniqueIndex(UniqueIndexType.Computed, key => key.Hash)
            .Index(key => key.PreviousHash!)
            .Index(key => key.Name, ConfigureNameIndex);
    }

    // A revoked key gives its name back
    private static void ConfigureNameIndex(ComputedIndex index)
    {
        index.Name = ApiKeyStorage.NameIndex;
        index.IsUnique = true;
        index.Casing = ComputedIndex.Casings.Lower;
        index.Predicate = "(data ->> 'RevokedAt') is null";
    }
}
