using Crawlstone.Engine.Infrastructure.Critterstack.Retention;

namespace Crawlstone.Engine.Tests.Infrastructure.Critterstack.Retention.Support;

// Rows that are only a number, and a database that does what the test says
public sealed class ScriptedRetention(int rows, Action<int>? beforeDelete = null) : IRetention
{
    public string Name => "Scripted";

    public int Rows { get; private set; } = rows;

    // How many rows each batch asked for
    public List<int> Batches { get; } = [];

    public Task<int> DeleteNextAsync(int most, CancellationToken cancellationToken)
    {
        Batches.Add(most);
        beforeDelete?.Invoke(most);

        var count = Math.Min(most, Rows);
        Rows -= count;

        return Task.FromResult(count);
    }
}
