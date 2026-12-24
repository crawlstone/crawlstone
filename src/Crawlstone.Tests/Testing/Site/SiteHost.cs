using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Tests.Testing.Site;

// One name of the test site; what it isn't told to answer is a 404, its robots.txt included
public sealed class SiteHost(string name, Func<int> port)
{
    private readonly ConcurrentQueue<string> _paths = new();

    private readonly ConcurrentDictionary<string, RequestDelegate> _pages = new();

    // Every request's path with its query, in the order they came
    public IReadOnlyList<string> Paths => [.. _paths];

    public Uri Url(string path) => new($"http://{name}:{port()}{path}");

    // The path without its query
    public SiteHost Answer(string path, RequestDelegate answer)
    {
        _pages[path] = answer;
        return this;
    }

    public async Task HandleAsync(HttpContext context)
    {
        _paths.Enqueue(context.Request.Path.Value + context.Request.QueryString.Value);

        if (_pages.TryGetValue(context.Request.Path.Value ?? "/", out var answer))
            await answer(context);
        else
            context.Response.StatusCode = StatusCodes.Status404NotFound;
    }
}
