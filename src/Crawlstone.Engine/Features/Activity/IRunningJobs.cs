namespace Crawlstone.Engine.Features.Activity;

/// <summary>The jobs the activity page shows, which the feature that runs them answers.</summary>
public interface IRunningJobs
{
    /// <summary>The newest of them.</summary>
    Task<IReadOnlyList<RunningJob>> ListAsync(int most, CancellationToken cancellationToken);
}
