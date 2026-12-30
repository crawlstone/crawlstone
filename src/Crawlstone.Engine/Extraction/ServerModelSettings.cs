using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Extraction;

// The one model of the server, for everyone
internal sealed class ServerModelSettings(IOptionsMonitor<LlmOptions> options) : IModelSettings
{
    public ValueTask<LlmOptions> GetAsync(Caller caller, CancellationToken cancellationToken) =>
        ValueTask.FromResult(options.CurrentValue);
}
