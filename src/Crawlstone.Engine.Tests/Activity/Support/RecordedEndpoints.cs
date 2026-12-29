using System.Security.Claims;
using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Tests.Testing.Http;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Tests.Activity.Support;

// Recorded API calls that end in each way a call can
public static class RecordedEndpoints
{
    public const string Working = "/api/test/recorded/working";

    public const string Failing = "/api/test/recorded/failing";

    public const string Crashing = "/api/test/recorded/crashing";

    public const string Waiting = "/api/test/recorded/waiting/{name}";

    public const string Nesting = "/api/test/recorded/nesting";

    public const string Unrecorded = "/api/test/recorded/not";

    public const long NestedBytes = 1_234;

    public const string Secret = "secret-of-an-exception";

    [RecordedRequest(RequestKind.Map)]
    [Authorize(Policies.Api)]
    [WolverinePost(Working)]
    public static Task<string> Work(ProblemBody body, ClaimsPrincipal user, RequestLog log) =>
        log.RecordAsync(RequestKind.Map, user.Caller, entry =>
        {
            entry.Describe(new Uri(body.Name), "{}");
            entry.Succeed(["Done with a warning."]);

            return Task.FromResult(entry.Id.ToString());
        });

    [RecordedRequest(RequestKind.Scrape)]
    [Authorize(Policies.Api)]
    [WolverineGet(Failing)]
    public static Task<string> Fail(ClaimsPrincipal user, RequestLog log) =>
        log.RecordAsync<string>(RequestKind.Scrape, user.Caller, _ =>
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.DnsFailed, "There is no such host.")));

    [RecordedRequest(RequestKind.Scrape)]
    [Authorize(Policies.Api)]
    [WolverineGet(Crashing)]
    public static string Crash() => throw new InvalidOperationException(Secret);

    // Runs until its caller leaves
    [RecordedRequest(RequestKind.Scrape)]
    [Authorize(Policies.Api)]
    [WolverineGet(Waiting)]
    public static Task<string> Wait(
        string name, ClaimsPrincipal user, RequestLog log, CancellationToken cancellationToken) =>
        log.RecordAsync(RequestKind.Scrape, user.Caller, async entry =>
        {
            WaitingCalls.Of(name).TrySetResult(entry.Id);
            await WaitingCalls.Never.WaitAsync(cancellationToken);

            return "";
        });

    // A search that scrapes a hit
    [RecordedRequest(RequestKind.Search)]
    [Authorize(Policies.Api)]
    [WolverineGet(Nesting)]
    public static Task<string> Nest(ClaimsPrincipal user, RequestLog log) =>
        log.RecordAsync(RequestKind.Search, user.Caller, _ =>
            log.RecordAsync(RequestKind.Scrape, user.Caller, inner =>
            {
                inner.Traffic.Add(NestedBytes);
                return Task.FromResult(inner.Id.ToString());
            }));

    [Authorize(Policies.Api)]
    [WolverineGet(Unrecorded)]
    public static string Answer() => "Not recorded";
}
