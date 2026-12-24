using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Crawlstone.Engine.Infrastructure.Persistence;

// Puts RedactedMartenLogger in place of Marten's own, through the host's loggers
public sealed class RedactedMartenLogging : IConfigureMarten
{
    public void Configure(IServiceProvider services, StoreOptions options) =>
        options.Logger(new RedactedMartenLogger(services.GetRequiredService<ILogger<IDocumentStore>>()));
}
