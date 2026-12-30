using System.Collections.Concurrent;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Scrape.Support;

// The server's model for everyone, which counts as their own for the callers a test names
public sealed class ScriptedOwners(IOptionsMonitor<LlmOptions> options) : IModelSettings
{
    private readonly ConcurrentDictionary<string, string> _owners = new();

    public void Add(Caller caller) => _owners[caller.Name] = caller.Name;

    public ValueTask<ModelChoice> GetAsync(Caller caller, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new ModelChoice(options.CurrentValue, _owners.GetValueOrDefault(caller.Name)));
}
