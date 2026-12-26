using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Fetch.Actions;

public class CallerScriptTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const int MostCharacters = 1_000_000;

    // Enough to be told from a result that fits, and no danger to the machine
    private const string Flood = "'x'.repeat(3000000)";

    [Theory]
    [InlineData("JSON.stringify = () => 5; 7")]
    [InlineData("JSON.stringify = () => 'no JSON'; 7")]
    [InlineData("JSON.stringify = () => ({ length: 1 }); 7")]
    [InlineData("Object.is = () => { throw 1; }; 7")]
    [InlineData("Object.prototype.then = done => done(" + Flood + "); 7")]
    [InlineData("Object.defineProperty(Object.prototype, 'json', { get: () => " + Flood + " }); 7")]
    [InlineData("Promise.prototype.then = done => done(" + Flood + "); 7")]
    [InlineData("Object.defineProperty(Promise.prototype, 'constructor', { get() { throw 1; } }); 7")]
    [InlineData("String.prototype.toString = String.prototype.valueOf = () => " + Flood + "; 7")]
    [InlineData("eval = () => " + Flood + "; 7")]
    [InlineData("let reads = 0; ({ toJSON: () => reads++ ? " + Flood + " : 7 })")]
    [InlineData("function up() { return up.caller; } try { up().start = 1; } catch { } 7")]
    public async Task Given_A_Script_That_Changes_The_Language_Its_Own_Result_And_The_Next_Arrive(string source)
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var (script, session) = await OpenAsync(lease);

        // Act
        var own = await script.RunAsync(source, Ct);
        var next = await script.RunAsync("['a', 2].join()", Ct);

        // Assert
        own.Value!.Value.GetRawText().Should().Be("7");
        next.Value!.Value.GetRawText().Should().Be("\"a,2\"");
        session.Largest.Should().BeLessThan(MostCharacters);
    }

    [Theory]
    [InlineData(Flood, "returned more than 1 MB")]
    [InlineData("({ toJSON: () => " + Flood + " })", "returned more than 1 MB")]
    [InlineData("throw new Error(" + Flood + ")", "threw an error (line 1)")]
    [InlineData("throw " + Flood, "threw an error")]
    [InlineData("Promise.reject(" + Flood + ")", "threw an error")]
    [InlineData("({ get a() { throw " + Flood + "; } })", "threw an error")]
    [InlineData("a syntax error", "threw an error (SyntaxError)")]
    [InlineData("missing.name", "threw an error (ReferenceError, line 1)")]
    [InlineData("const a = 1;\nnull.b; return a", "threw an error (TypeError, line 2)")]
    [InlineData("const e = new Error('secret'); e.name = 'secret'; throw e", "threw an error (line 1)")]
    [InlineData("}; document.title = 'ran'; { return", "threw an error (SyntaxError)")]
    [InlineData("throw null", "threw an error")]
    [InlineData("throw { toString() { throw 1; } }", "threw an error")]
    [InlineData("throw Symbol('a')", "threw an error")]
    [InlineData("1n", "threw an error (TypeError)")]
    [InlineData("'\\ud83d'", "returned text that is not valid Unicode")]
    [InlineData("({ ['a\\udc00']: 1 })", "returned text that is not valid Unicode")]
    [InlineData("'\\\\' + '\\ud83d'", "returned text that is not valid Unicode")]
    [InlineData("JSON.rawJSON('\"\\\\uD83D\"')", "returned text that is not valid Unicode")]
    [InlineData("({ a: [JSON.rawJSON('\"\\\\uDe00\\\\uD83d\"')] })", "returned text that is not valid Unicode")]
    [InlineData("JSON.rawJSON('\"\\ud83d\"')", "returned text that is not valid Unicode")]
    public async Task Given_A_Script_Without_A_Result_Crawlstone_Can_Take_None_Of_It_Arrives(string source, string why)
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var (script, session) = await OpenAsync(lease);

        // Act
        var run = () => script.RunAsync(source, Ct);

        // Assert
        await run.Should().ThrowAsync<ActionFailedException>().WithMessage(why);
        session.Largest.Should().BeLessThan(MostCharacters);
    }

    [Fact]
    public async Task Given_A_Script_With_A_Return_It_Runs_Once()
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var (script, _) = await OpenAsync(lease);
        const string count = "globalThis.runs = (globalThis.runs ?? 0) + 1;";

        // Act
        await script.RunAsync($"{count} return 'done'", Ct);
        await script.RunAsync($"{count} (() => {{ return 'done'; }})()", Ct);
        var failing = () => script.RunAsync($"{count} eval('return 1')", Ct);
        await failing.Should().ThrowAsync<ActionFailedException>();
        var runs = await script.RunAsync("runs", Ct);

        // Assert
        runs.Value!.Value.GetInt32().Should().Be(3);
    }

    [Theory]
    [InlineData("undefined", "undefined", null)]
    [InlineData("'\\ud83d\\ude00'", "string", "\"\ud83d\ude00\"")]
    [InlineData("'\\\\ud83d'", "string", "\"\\\\ud83d\"")]
    [InlineData("JSON.rawJSON('\"\\\\ud83d\\\\uDE00\"')", "object", "\"\\ud83d\\uDE00\"")]
    [InlineData("null", "null", "null")]
    [InlineData("(() => 1)", "function", null)]
    [InlineData("'a:b'", "string", "\"a:b\"")]
    [InlineData("new Promise(done => setTimeout(() => done(true), 120))", "boolean", "true")]
    [InlineData("'x'.repeat(999998).length", "number", "999998")]
    [InlineData("return 1 + 1", "number", "2")]
    [InlineData("let n = 0; for await (const x of [1, 2]) n += x; return n", "number", "3")]
    [InlineData("var f; function f() { return 5; } f()", "number", "5")]
    [InlineData("const a = await Promise.resolve(3); return a // the end", "number", "3")]
    [InlineData("if (document.body) return; 'never'", "undefined", null)]
    [InlineData("(() => { return 4; })()", "number", "4")]
    [InlineData("'to return x'", "string", "\"to return x\"")]
    public async Task Tells_The_Type_And_The_Value(string source, string type, string? value)
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var (script, _) = await OpenAsync(lease);

        // Act
        var output = await script.RunAsync(source, Ct);
        var written = output.Value?.GetRawText();

        // Assert
        written.Should().Be(value);
        output.Type.Should().Be(type);
    }

    [Fact]
    public async Task Given_A_Variable_Of_An_Earlier_Script_The_Next_One_Sees_It()
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var (script, _) = await OpenAsync(lease);

        // Act
        await script.RunAsync("globalThis.seen = 3", Ct);
        var next = await script.RunAsync("seen", Ct);

        // Assert
        next.Value!.Value.GetInt32().Should().Be(3);
    }

    [Fact]
    public async Task Given_A_Script_That_Leaves_The_Page_The_Next_One_Runs_On_The_Next()
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var (script, _) = await OpenAsync(lease);

        // Act
        var left = await script.RunAsync("location.href = '/next'; new Promise(() => { })", Ct);
        var next = await script.RunAsync("document.title", Ct);

        // Assert
        left.Should().Be(new ScriptOutput("undefined", null));
        next.Value!.Value.GetString().Should().Be("Next");
    }

    private async Task<(CallerScript Script, MeasuredSession Session)> OpenAsync(BrowserLease lease)
    {
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(Pages.Page))
            .Answer("/next", SiteAnswers.Html("<title>Next</title>"));

        var page = await lease.Context.NewPageAsync();
        var session = new MeasuredSession(await lease.Context.NewCDPSessionAsync(page));
        await page.GotoAsync(host.Url("/").AbsoluteUri);

        return (new CallerScript(page, session, Host.Services.GetRequiredService<NetworkClock>()), session);
    }
}
