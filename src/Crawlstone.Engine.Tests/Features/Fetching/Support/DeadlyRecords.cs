using Crawlstone.Engine.Features.Fetching.Browsing;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// Ends the first Chrome during the last step of its start, and holds that until the pool knows
internal sealed class DeadlyRecords(string folder, RetirementLog log, CancellationToken cancellationToken)
    : ChromeRecords(folder, NullLogger<ChromeRecords>.Instance)
{
    public ProcessIdentity? Killed { get; private set; }

    public override void Add(ProcessIdentity chrome, string? profile)
    {
        base.Add(chrome, profile);
        if (Killed is not null) return;

        Killed = chrome;
        chrome.Kill();
        log.Retired.Wait(cancellationToken);
    }
}
