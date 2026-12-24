namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>Which jobs the list shows; what is null doesn't narrow them.</summary>
public sealed record JobRowFilter(JobStatus? Status = null, JobKind? Kind = null, Guid? KeyId = null)
{
    public bool IsNarrowed => Status is not null || Kind is not null || KeyId is not null;
}
