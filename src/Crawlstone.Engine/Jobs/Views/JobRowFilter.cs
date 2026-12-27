using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Views;

/// <summary>
/// Which jobs the list shows.
/// </summary>
/// <param name="Status">Shows jobs with this status only, <c>null</c> for all.</param>
/// <param name="Kind">Shows jobs of this kind only, <c>null</c> for both.</param>
/// <param name="KeyId">Shows jobs of this API key only, <c>null</c> for all.</param>
/// <param name="KeyIds">
/// Whose jobs these are: those of one of these API keys, <c>null</c> for all and an empty set for none.
/// It is not a narrowing the reader chose, so <see cref="IsNarrowed"/> ignores it.
/// </param>
public sealed record JobRowFilter(
    JobStatus? Status = null, JobKind? Kind = null, Guid? KeyId = null, IReadOnlyCollection<Guid>? KeyIds = null)
{
    /// <summary>
    /// Whether any filter is set.
    /// </summary>
    public bool IsNarrowed => Status is not null || Kind is not null || KeyId is not null;
}
