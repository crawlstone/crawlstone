using System.Collections.Concurrent;
using System.Text.Json;
using Flint.Infrastructure.Settings;
using Flint.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Flint.Tests.Contract.Support;

public sealed class ContractFixture(PostgresServer server) : FixtureBase(server)
{
    private readonly ConcurrentDictionary<string, object[]> _hits = new();

    // What the SearXNG stand-in finds for a query; for any other it finds nothing
    public void SearchFinds(string query, params object[] hits) => _hits[query] = hits;

    protected override void Configure(IWebHostBuilder builder)
    {
        base.Configure(builder);
        Site.Host("127.0.0.1").Answer("/search", AnswerSearchAsync);
        builder.UseSetting("CHROME_PATH", TestChrome.Path);
        builder.UseSetting(
            RuntimeSettingsRegistration.KeyOf("Search:SearXng:BaseUrl"), $"http://127.0.0.1:{Site.Port}");
    }

    private async Task AnswerSearchAsync(HttpContext context)
    {
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        var found = _hits.GetValueOrDefault(form["q"]!) ?? [];
        var answer = JsonSerializer.Serialize(new { results = found });
        await SiteAnswers.Text(answer, "application/json")(context);
    }
}
