namespace Crawlstone.Engine.Features.Fetching.Ladder;

/// <summary>
/// What an attempt came to, as far as it decides about the next one.
/// </summary>
public enum StepResult
{
    /// <summary>
    /// A page that was judged fine.
    /// </summary>
    Ok,

    /// <summary>
    /// The site refused the page.
    /// </summary>
    Blocked,
    /// <summary>
    /// The site refused a file, which it would refuse a browser the same way.
    /// </summary>
    BlockedFile,

    /// <summary>
    /// A page without content.
    /// </summary>
    Empty,

    /// <summary>
    /// Something that is no page and has no content.
    /// </summary>
    EmptyFile,
    /// <summary>
    /// The content comes only when a script runs.
    /// </summary>
    NeedsScript,

    /// <summary>
    /// A guess that a script writes the content, which says nothing about the host.
    /// </summary>
    MayNeedScript,

    /// <summary>
    /// The browser's page, whose script had not written it in time.
    /// </summary>
    Unfinished,

    /// <summary>
    /// The browser's address holds a file, which a plain HTTP request reads.
    /// </summary>
    Download,

    /// <summary>
    /// Chrome itself did not work.
    /// </summary>
    NoBrowser,

    /// <summary>
    /// The proxy did not work, so the site was not asked.
    /// </summary>
    ProxyDown,

    /// <summary>
    /// A failure that no other way of fetching can change.
    /// </summary>
    Final,
    /// <summary>
    /// The site could not be reached.
    /// </summary>
    Unreachable,
    /// <summary>
    /// The answer broke off or could not be used.
    /// </summary>
    Broken,

    /// <summary>
    /// Like <see cref="Broken"/> for this page, but a slow moment says nothing about the host.
    /// </summary>
    TimedOut
}
