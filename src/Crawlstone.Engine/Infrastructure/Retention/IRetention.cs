namespace Crawlstone.Engine.Infrastructure.Retention;

/// <summary>A kind of row that has its time.</summary>
public interface IRetention
{
    /// <summary>What the log calls these rows.</summary>
    string Name { get; }

    /// <summary>
    /// Deletes the longest expired rows, `most` of them in one short transaction, and returns how many. It passes over
    /// a row someone else holds.
    /// </summary>
    Task<int> DeleteNextAsync(int most, CancellationToken cancellationToken);
}
