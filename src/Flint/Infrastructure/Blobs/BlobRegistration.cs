using Flint.Infrastructure.Retention;
using Marten;

namespace Flint.Infrastructure.Blobs;

public static class BlobRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddFlintBlobs()
        {
            services.ConfigureMarten(BlobTable.Configure);
            services.AddSingleton(provider => new BlobTable(
                provider.GetRequiredService<IDocumentStore>().Options.DatabaseSchemaName));
            services.AddSingleton<IBlobStore, BlobStore>();
            services.AddSingleton<IRetention, BlobRetention>();

            return services;
        }
    }
}
