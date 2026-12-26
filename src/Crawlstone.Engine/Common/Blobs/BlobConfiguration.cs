using Crawlstone.Engine.Critterstack.Retention;
using Marten;

namespace Crawlstone.Engine.Common.Blobs;

public static class BlobConfiguration
{
    public static IServiceCollection AddCrawlstoneBlobs(this IServiceCollection services)
    {
        services.ConfigureMarten(BlobTable.Configure);
        services.AddSingleton(provider => new BlobTable(
            provider.GetRequiredService<IDocumentStore>().Options.DatabaseSchemaName));
        services.AddSingleton<IBlobStore, BlobStore>();
        services.AddSingleton<IRetention, BlobRetention>();

        return services;
    }
}
