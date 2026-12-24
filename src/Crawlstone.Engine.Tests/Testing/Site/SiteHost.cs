using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Testing.Site;

// One made-up host of the test site; what it isn't told to answer is a 404, its robots.txt included
public sealed class SiteHost(string name, Func<bool, int> portOf, Func<int> oldSecurePort)
{
    private readonly ConcurrentQueue<SiteRequest> _requests = new();

    private readonly ConcurrentDictionary<string, RequestDelegate> _pages = new();

    public string Name { get; } = name;

    // Every request in the order it came
    public IReadOnlyList<SiteRequest> Requests => [.. _requests];

    public IReadOnlyList<string> Paths => [.. _requests.Select(request => request.Path)];

    // How many forms were sent here, whatever became of each
    public int Forms => _requests.Count(request => HttpMethods.IsPost(request.Method));

    public Uri Url(string path) => new($"http://{Name}:{portOf(false)}{path}");

    // The same pages over https, with a certificate nobody trusts
    public Uri SecureUrl(string path) => new($"https://{Name}:{portOf(true)}{path}");

    // And from a server that speaks HTTP/1.1 alone, whose connections serve one request after another
    public Uri OldSecureUrl(string path) => new($"https://{Name}:{oldSecurePort()}{path}");

    // The path without its query
    public SiteHost Answer(string path, RequestDelegate answer)
    {
        _pages[path] = answer;
        return this;
    }

    public SiteHost Robots(string content) => Answer("/robots.txt", SiteAnswers.Text(content));

    public async Task HandleAsync(HttpContext context)
    {
        _requests.Enqueue(Record(context.Request));

        if (_pages.TryGetValue(context.Request.Path.Value ?? "/", out var answer))
            await answer(context);
        else
            context.Response.StatusCode = StatusCodes.Status404NotFound;
    }

    private SiteRequest Record(HttpRequest request)
    {
        var headers = request.Headers
            .Select(header => KeyValuePair.Create(header.Key, header.Value.ToString()))
            .ToList();

        return new SiteRequest(
            Host: Name,
            Method: request.Method,
            Path: request.Path.Value + request.QueryString.Value,
            Protocol: request.Protocol,
            Headers: headers,
            At: TimeProvider.System.GetTimestamp());
    }
}
