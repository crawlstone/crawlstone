using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Scrape.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Support;

// Files sent to `/v2/parse` as Firecrawl's clients do
public abstract class ParseTestBase(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    private IssuedApiKey? _key;

    protected Task<IScenarioResult> ParseAsync(string text, string name, string? type, string? options, int status) =>
        ParseAsync(Encoding.UTF8.GetBytes(text), name, type, options, status);

    protected Task<IScenarioResult> ParseAsync(byte[] file, string name, string? type, string? options, int status)
    {
        var form = new MultipartFormDataContent();
        if (options is not null) form.Add(PlainField(options), "options");
        form.Add(FileOf(file, type), "file", name);

        return SendAsync(form, status);
    }

    protected async Task<IScenarioResult> SendAsync(MultipartFormDataContent form, int status)
    {
        var key = _key ??= await IssueKeyAsync();

        return await Host.Scenario(scenario =>
        {
            scenario.Post.MultipartFormData(form).ToUrl(PostCompatParseEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });
    }

    protected static ByteArrayContent FileOf(byte[] file, string? type)
    {
        var content = new ByteArrayContent(file);
        if (type is not null) content.Headers.ContentType = MediaTypeHeaderValue.Parse(type);

        return content;
    }

    // Without a content type, as the SDKs send it
    protected static StringContent PlainField(string text)
    {
        var content = new StringContent(text);
        content.Headers.ContentType = null;

        return content;
    }

    protected static JsonObject DataOf(IScenarioResult result)
    {
        var body = JsonNode.Parse(result.ReadAsText())!;
        body["success"]!.GetValue<bool>().Should().BeTrue();

        return body["data"]!.AsObject();
    }

    protected static string MarkdownOf(IScenarioResult result) => DataOf(result)["markdown"]!.GetValue<string>();
}
