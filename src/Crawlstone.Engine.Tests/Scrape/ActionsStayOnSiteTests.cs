using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Bounds;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Scrape;

// What a request's actions type can be a password, which is for the site the caller named and for nobody else
public class ActionsStayOnSiteTests(ActionFixture fixture) : TestBase(fixture), IClassFixture<ActionFixture>
{
    private const string NoneRan = "The address led to another site, so no action ran. " + ActionBounds.Advice;

    private static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    private static PageAction Password => new TypeAction { Selector = "#password", Text = "abc" };

    [Theory]
    [InlineData("redirect")]
    [InlineData("meta refresh")]
    [InlineData("script")]
    [InlineData("script after a moment")]
    public async Task Given_An_Address_That_Leads_To_Another_Site_No_Action_Runs_There(string way)
    {
        // Arrange
        var other = NewSite().WithLogin();
        var site = NewSite().Answer("/", LeadingTo(other.Url("/"), way));

        // Act
        var result = await ScrapeAsync(With(site.Url("/"), Password, new ClickAction { Selector = "#send" }));

        // Assert
        other.Got.Should().BeEmpty();
        result.Markdown.Should().Contain("Sign in");
        result.FinalUrl.Should().Be(other.Url("/"));
        result.Warnings.Should().Equal(NoneRan);
        result.Actions!.Outcomes.Select(outcome => outcome.Status)
            .Should().Equal(ActionStatus.Skipped, ActionStatus.Skipped);
    }

    [Fact]
    public async Task Given_A_Secure_Address_That_Leads_To_Plain_Http_On_Its_Host_No_Action_Runs_There()
    {
        // Arrange
        var site = NewSite().WithLogin("/login");
        site.Answer("/", SiteAnswers.Redirect(site.Url("/login")));

        // Act
        var result = await ScrapeAsync(With(site.SecureUrl("/"), Password));

        // Assert
        site.Got.Should().BeEmpty();
        result.FinalUrl.Should().Be(site.Url("/login"));
        result.Warnings.Should().Equal(NoneRan);
    }

    [Theory]
    [InlineData("type")]
    [InlineData("click")]
    [InlineData("press")]
    [InlineData("script")]
    public async Task Given_A_Page_That_Leaves_Its_Site_Behind_An_Action_The_Next_One_Does_Not_Run(string type)
    {
        // Arrange
        var other = NewSite().WithLogin();
        var site = NewSite().Answer("/", SiteAnswers.Html(LeavingOnScroll(other.Url("/"))));

        // Act
        var result = await ScrapeAsync(With(site.Url("/"), new ScrollAction(), ActionOf(type)));

        // Assert
        other.Got.Should().BeEmpty();
        result.FinalUrl.Should().Be(other.Url("/"));
        result.Warnings.Should().ContainSingle(warning => warning.Contains("actions[1]"));
    }

    [Theory]
    [InlineData("type")]
    [InlineData("click")]
    public async Task Given_A_Page_That_Leaves_While_An_Action_Waits_For_Its_Element_It_Does_Not_Run(string type)
    {
        // Arrange
        var other = NewSite().WithLogin();
        var site = NewSite().Answer("/", SiteAnswers.Html(LeavingOnScroll(other.Url("/"), afterMs: 1_500)));

        // Act
        var result = await ScrapeAsync(With(site.Url("/"), new ScrollAction(), ActionOf(type)));

        // Assert
        other.Got.Should().BeEmpty();
        result.Warnings.Should().ContainSingle(warning => warning.Contains("actions[1]"));
    }

    [Fact]
    public async Task Given_A_Page_That_Leaves_While_Something_Is_Typed_The_Rest_Does_Not_Follow_It()
    {
        // Arrange
        const int length = 100;
        var other = NewSite().WithLogin();
        var leaves = $"addEventListener('keydown', () => {{ location.href = '{other.Url("/")}'; }}, {{ once: true }})";
        var site = NewSite().Answer("/", SiteAnswers.Html($"{LoginSite.Html}<script>{leaves}</script>"));
        var typed = new TypeAction { Selector = "#user", Text = new string('a', length) };

        // Act
        var result = await ScrapeAsync(With(site.Url("/"), typed, Password, new ScrapeAction()));

        // Assert
        other.Got.Should().BeEmpty();
        result.Warnings.Should().ContainSingle(warning => warning.Contains("actions[1] (type `#password`)"));
        result.Actions!.Outcomes.Select(outcome => outcome.Status)
            .Should().Equal(ActionStatus.Applied, ActionStatus.Skipped, ActionStatus.Skipped);
        result.Actions.Outcomes[2].Error.Should().Be(result.Warnings.Single());
    }

    [Fact]
    public async Task Given_A_Click_That_Leads_To_Another_Site_The_Next_Actions_Run_There()
    {
        // Arrange
        var other = NewSite().WithLogin();
        var link = $"<h1>Shop</h1><a id=\"login\" href=\"{other.Url("/")}\">Login</a>";
        var site = NewSite().Answer("/", SiteAnswers.Html(link));
        var send = new ClickAction { Selector = "#send" };

        // Act
        var result = await ScrapeAsync(With(site.Url("/"), new ClickAction { Selector = "#login" }, Password, send));

        // Assert
        result.Warnings.Should().BeEmpty();
        other.Got.Should().BeEquivalentTo(["a", "b", "c", "click send"]);
    }

    [Fact]
    public async Task Given_An_Address_That_Leads_Away_And_Back_Its_Actions_Run()
    {
        // Arrange
        var other = NewSite();
        var site = NewSite().WithLogin("/login");
        other.Answer("/", LeadingTo(site.Url("/login"), "script"));
        site.Answer("/", LeadingTo(other.Url("/"), "script"));

        // Act
        var result = await ScrapeAsync(With(site.Url("/"), Password));

        // Assert
        result.Warnings.Should().BeEmpty();
        site.Got.Should().BeEquivalentTo(["a", "b", "c"]);
    }

    // The page stays where it is
    [Theory]
    [InlineData("nothing")]
    [InlineData("a file")]
    public async Task Given_A_Page_That_Is_Sent_To_Another_Site_And_Gets_No_Page_There_Its_Actions_Run(string what)
    {
        // Arrange
        var answer = what == "nothing"
            ? SiteAnswers.Status(204)
            : SiteAnswers.Text("a,b", "text/csv").With("Content-Disposition", "attachment");

        var other = NewSite().Answer("/", answer);
        var text = string.Concat(Enumerable.Repeat("Your download starts in a moment. ", 10));
        var leaves = $"<p>{text}</p><script>location.href = '{other.Url("/")}'</script>";
        var site = NewSite().Answer("/", SiteAnswers.Html($"{LoginSite.Html}{leaves}"));

        // Act
        var result = await ScrapeAsync(With(site.Url("/"), Password));

        // Assert
        other.Requests.Should().Contain(request => request.Path == "/");
        result.Warnings.Should().BeEmpty();
        site.Got.Should().BeEquivalentTo(["a", "b", "c"]);
    }

    private static PageAction ActionOf(string type) =>
        type switch
        {
            "type" => Password,
            "click" => new ClickAction { Selector = "#send" },
            "press" => new PressAction { Key = "a" },
            _ => new ScriptAction { Source = "fetch('/got?script')" }
        };

    private static RequestDelegate LeadingTo(Uri url, string way) =>
        way switch
        {
            "redirect" => SiteAnswers.Redirect(url),
            "meta refresh" => SiteAnswers.Html($"<meta http-equiv=\"refresh\" content=\"0; url={url}\"><p>Moved</p>"),
            "script" => SiteAnswers.Html($"<p>Moved</p><script>location.href = '{url}'</script>"),
            _ => SiteAnswers.Html($"<p>Moved</p><script>setTimeout(() => location.href = '{url}', 200)</script>")
        };

    private static string LeavingOnScroll(Uri url, int afterMs = 0) =>
        $$"""
        <!doctype html>
        <h1>Shop</h1>
        <div style="height:3000px">tall</div>
        <script>
            addEventListener('scroll', () => setTimeout(() => location.href = '{{url}}', {{afterMs}}), { once: true });
        </script>
        """;

    private SiteHost NewSite() => Fixture.Site.NewHost();

    private static ScrapeRequest With(Uri url, params PageAction[] actions) =>
        new()
        {
            Url = url,
            Browser = new BrowserOptions { Actions = actions },
            Request = new RequestOptions { SkipTlsVerification = true }
        };

    private Task<ScrapeResult> ScrapeAsync(ScrapeRequest request) =>
        Host.Services.GetRequiredService<IScraper>().ScrapeAsync(request, Member, Ct);
}
