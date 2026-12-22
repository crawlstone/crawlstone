using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Counts what a page makes Playwright's process keep, which has no bound of its own: messages of any length, from
/// frames and workers too, and every request. All pages of a Chrome share that process.
/// </summary>
internal sealed class PageFlood
{
    // Far more than pages do that log for their developers or load without an end
    private const long MostCharacters = 10_000_000;

    private const int MostMessages = 20_000;

    private const int MostRequests = 5_000;

    private readonly TaskCompletionSource _passed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private long _characters;

    private int _messages;

    private int _requests;

    private PageFlood()
    {
    }

    /// <summary>Completes when the page has gone past one of the limits.</summary>
    public Task Passed => _passed.Task;

    public static PageFlood Watch(IBrowserContext context)
    {
        var flood = new PageFlood();
        context.Request += (_, _) => flood.AddRequest();
        context.Console += (_, message) => flood.AddMessage(message.Text);
        context.WebError += (_, error) => flood.AddMessage(error.Error);

        return flood;
    }

    private void AddRequest()
    {
        if (Interlocked.Increment(ref _requests) > MostRequests) _passed.TrySetResult();
    }

    private void AddMessage(string text)
    {
        var isPassed = Interlocked.Add(ref _characters, text.Length) > MostCharacters
            || Interlocked.Increment(ref _messages) > MostMessages;

        if (isPassed) _passed.TrySetResult();
    }
}
