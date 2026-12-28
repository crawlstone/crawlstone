namespace Crawlstone.Engine.Infrastructure.Critterstack.Retention;

/// <summary>
/// A kind of row that expires.
/// </summary>
public interface IRetention
{
    /// <summary>
    /// What the log calls these rows.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Deletes the longest expired rows in one short transaction.
    /// It passes over a row someone else holds.
    /// </summary>
    /// <param name="most">How many rows to delete at most.</param>
    /// <param name="cancellationToken">Cancels the deletion.</param>
    /// <returns>How many rows were deleted.</returns>
    Task<int> DeleteNextAsync(int most, CancellationToken cancellationToken);
}
