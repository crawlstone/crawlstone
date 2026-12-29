using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Tests.Testing.Http;

namespace Crawlstone.Engine.Tests.Infrastructure.Errors.Support;

public sealed class CompatErrorAssertions(IScenarioResult result)
{
    private static readonly string[] Members = ["success", "error", "code"];

    private static readonly string[] Optional = ["details", "jobId"];

    // Nothing but the members Firecrawl's clients know, each of the type they read; returns the sentence
    public string CompatError(string code)
    {
        var body = JsonNode.Parse(result.ReadAsText())!.AsObject();
        var names = body.Select(member => member.Key);
        var requestId = result.Context.Response.Headers[RequestIds.Header].ToString();

        names.Except(Optional).Should().Equal(Members);
        body["success"]!.GetValue<bool>().Should().BeFalse();
        body["code"]!.GetValue<string>().Should().Be(code);
        body["error"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        body["error"]!.GetValue<string>().Should().NotContain(ProblemEndpoints.Secret);
        body["details"]?.AsArray().Should().NotBeEmpty();
        result.Context.Response.ContentType.Should().StartWith("application/json");
        requestId.Should().NotBeEmpty();

        return body["error"]!.GetValue<string>();
    }

    public void CompatRefusal(string field)
    {
        CompatError("INVALID_REQUEST");
        var details = JsonNode.Parse(result.ReadAsText())!["details"]!.AsArray();
        var paths = details.Select(detail => PathOf(detail!["path"]!.AsArray()));
        paths.Should().Contain(field);
    }

    // `["formats", 1]` as `formats[1]`
    private static string PathOf(JsonArray path)
    {
        var steps = path.Select(step => step!.GetValueKind() is JsonValueKind.Number
            ? $"[{step}]"
            : $".{step}");

        return string.Concat(steps).TrimStart('.');
    }
}
