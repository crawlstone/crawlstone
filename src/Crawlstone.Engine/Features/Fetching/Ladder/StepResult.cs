namespace Crawlstone.Engine.Features.Fetching.Ladder;

/// <summary>What an attempt came to, as far as it decides about the next one.</summary>
public enum StepResult
{
    Ok,

    // The site refused; a file is refused the same way in a browser
    Blocked,
    BlockedFile,

    Empty,

    // Something that is no page and has no content
    EmptyFile,
    NeedsScript,

    // A guess, which is worth a browser for this page and says nothing about the host
    MayNeedScript,

    // The browser's page, whose script had not written it in time
    Unfinished,

    // The browser's address holds a file, which the HTTP rung reads
    Download,

    // Chrome itself did not work
    NoBrowser,

    // Nor the proxy, so the site was not asked
    ProxyDown,

    // See `FailureStage`
    Final,
    Unreachable,
    Broken,

    // As `Broken` for this page, but a slow moment says nothing about the host
    TimedOut
}
