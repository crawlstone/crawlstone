using System.Diagnostics;
using System.Text.Json;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;

[Collection(nameof(SecrecyTestCollection))]
public abstract class SecrecyTestBase(SecrecyFixture fixture) : TestBase(fixture)
{
    private readonly List<string> _keys = [];

    protected new SecrecyFixture Fixture { get; } = fixture;

    private readonly ActivityTraceId _trace = ActivityTraceId.CreateRandom();

    protected TestSite Site => Fixture.Site;

    protected SecrecyTestData Secrets => Data.Of<SecrecyTestData>();

    protected static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    // The headers of a caller who is signed in at the site
    protected Dictionary<string, string> Headers =>
        new()
        {
            ["Authorization"] = $"Bearer {Secrets.Header}",
            ["X-Kunde"] = Secrets.Header,
            ["Cookie"] = $"session={Secrets.Cookie}"
        };

    // What the test holds, with the keys of its calls and the one that signs the webhooks
    protected IReadOnlyList<string> Hidden => [.. Secrets.All, .. _keys, SecrecyFixture.SigningSecret];

    // The request log keeps the URL, and hides only what a name gives away
    protected IReadOnlyList<string> HiddenInTheRequestLog => [.. Hidden.Where(secret => secret != Secrets.Unnamed)];

    // The log and the spans with a secret in them; the request is on record, so all it logs is there
    protected IReadOnlyList<string> Leaks =>
        [.. Fixture.Log.Lines.Concat(Fixture.Trace.Lines).Where(line => Hidden.Any(line.Contains))];

    // The spans of this test's requests
    protected IReadOnlyList<string> Spans => Fixture.Trace.LinesOf(_trace);

    protected T Service<T>() where T : notnull => Host.Services.GetRequiredService<T>();

    protected Task<(string Answer, RequestRecord Record)> PostAsync(string route, object request, int status) =>
        PostTextAsync(route, JsonSerializer.Serialize(request), status);

    protected async Task<(string Answer, RequestRecord Record)> PostTextAsync(string route, string body, int status)
    {
        var key = await Service<ApiKeyAdministration>().IssueAsync(new IssueApiKey(Secrets.Name), Member, Ct);
        _keys.Add(key.Secret.Reveal());

        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(route);
            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.WithRequestHeader("traceparent", $"00-{_trace}-{ActivitySpanId.CreateRandom()}-01");
            scenario.StatusCodeShouldBe(status);
        });

        return (result.ReadAsText(), await Host.WaitForRecordAsync(result.RequestId, Ct));
    }

    // As the request log keeps it
    protected static string TextOf(RequestRecord record) => JsonSerializer.Serialize(record);

    // The records of all requests so far, those a job makes for its pages too
    protected async Task<IReadOnlyList<string>> RecordsAsync()
    {
        await using var session = NewSession();
        var records = await session.Query<RequestRecord>().ToListAsync(Ct);

        return [.. records.Select(TextOf)];
    }
}
