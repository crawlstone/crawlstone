using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Crawlstone.Engine.Infrastructure.Critterstack.Persistence;

/// <summary>
/// Puts <see cref="RedactedMartenLogger"/> in place of Marten's own.
/// </summary>
public sealed class RedactedMartenLogging : IConfigureMarten
{
    public void Configure(IServiceProvider services, StoreOptions options) =>
        options.Logger(new RedactedMartenLogger(services.GetRequiredService<ILogger<IDocumentStore>>()));
}
