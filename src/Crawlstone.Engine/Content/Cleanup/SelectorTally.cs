namespace Crawlstone.Engine.Content.Cleanup;

/// <summary>
/// What selectors have cost so far, for several walks that share one <see cref="SelectorWork.Max"/>.
/// </summary>
public sealed class SelectorTally
{
    /// <summary>
    /// The cost up to now.
    /// </summary>
    public long Taken { get; set; }
}
