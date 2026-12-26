using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Tests.Jobs.Support;

// The pages of a job that come to their end in any order: some always wait, and chance says which one goes next
public sealed class ShuffledPages(int count, int seed)
{
    // Fewer than there are workers, or none would be left to bring another page
    private const int Waiting = 4;

    private const int LargeEvery = 17;

    // Three of them are more than one answer holds
    private static readonly string Large = new('x', 3_600_000);

    private readonly Lock _changing = new();

    private readonly Random _random = new(seed);

    private readonly List<TaskCompletionSource> _held = [];

    private int _asked;

    public async Task<ScrapeResult> AnswerAsync(ScrapeRequest request, CancellationToken cancellationToken)
    {
        await TakeTurn().WaitAsync(cancellationToken);
        var isLarge = int.Parse(request.Url.AbsolutePath[1..], null) % LargeEvery == 0;

        return ScriptedSite.PageOf(request.Url, markdown: isLarge ? Large : null);
    }

    private Task TakeTurn()
    {
        var turn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        lock (_changing)
        {
            _held.Add(turn);
            _asked++;

            while (_held.Count > (_asked == count ? 0 : Waiting))
            {
                var next = _random.Next(_held.Count);
                _held[next].SetResult();
                _held.RemoveAt(next);
            }
        }

        return turn.Task;
    }
}
