using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

// Counts the messages and requests a page piles up in Playwright's process, unbounded and shared by all pages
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

    // Completes when the page has gone past one of the limits
    public Task Passed => _passed.Task;

    public static PageFlood Watch(IBrowserContext context)
    {
        var flood = new PageFlood();
        context.Request += (_, request) => flood.AddRequest(request);
        context.Console += (_, message) => flood.AddMessage(message.Text);
        context.WebError += (_, error) => flood.AddMessage(error.Error);

        return flood;
    }

    private void AddRequest(IRequest request)
    {
        Add(request.Url.Length + (request.PostDataBuffer?.Length ?? 0));
        if (Interlocked.Increment(ref _requests) > MostRequests) _passed.TrySetResult();
    }

    private void AddMessage(string text)
    {
        Add(text.Length);
        if (Interlocked.Increment(ref _messages) > MostMessages) _passed.TrySetResult();
    }

    private void Add(long characters)
    {
        if (Interlocked.Add(ref _characters, characters) > MostCharacters) _passed.TrySetResult();
    }
}
