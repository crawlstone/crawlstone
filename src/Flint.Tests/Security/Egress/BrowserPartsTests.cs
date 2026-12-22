using Flint.Features.Fetching.Browsing;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Security.Egress.Support;
using Flint.Tests.Testing.Site;
using Microsoft.Playwright;

namespace Flint.Tests.Security.Egress;

// What a page loads by itself: fetches, pictures, scripts, frames and web sockets
public class BrowserPartsTests : BrowserPoolTestBase
{
    private const string Done = "() => document.title === 'done'";

    [Fact]
    public async Task Given_A_Site_That_Redirects_Its_Parts_Inside_The_Network_Every_One_Is_Refused()
    {
        // Arrange
        var host = Site.NewHost();
        var inside = Site.AllInside("parts");
        var parts = host.RedirectingTo(inside);
        host.Answer("/", SiteAnswers.Html(LoadingPages.Loading(LoadingPages.Following, parts)));
        using var lease = await LeaseAsync();

        // Act
        await RunAsync(lease, host.Url("/"));
        var missed = inside.Where(url => !IsRefused(lease, url)).ToList();

        // Assert
        Site.Reached("parts").Should().BeEmpty();
        missed.Should().BeEmpty();
        host.PathsIn("to").Should().HaveCount(parts.Count * LoadingPages.Following.Count);
    }

    [Theory]
    [MemberData(nameof(LoadingPages.Ways), MemberType = typeof(LoadingPages))]
    public async Task Given_A_Name_With_A_Private_Address_No_Part_Gets_There(string way)
    {
        // Arrange
        var name = $"{way}.example";
        var inside = Site.InsideAt(name, "parts");
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(LoadingPages.Loading([way], inside)));
        Site.Resolver.AnswerPrivate(name);
        using var lease = await LeaseAsync();

        // Act
        await RunAsync(lease, host.Url("/"));

        // Assert
        Site.Reached("parts").Should().BeEmpty();
        IsRefused(lease, inside).Should().BeTrue();
    }

    [Theory]
    [MemberData(nameof(LoadingPages.Ways), MemberType = typeof(LoadingPages))]
    public async Task Given_A_Page_Whose_Own_Name_Turns_Private_Its_Parts_Do_Not_Get_There(string way)
    {
        // Arrange
        var name = $"{way}.example";
        var inside = Site.InsideAt(name, "parts");
        var page = SiteAnswers.Html(LoadingPages.Loading([way], inside));
        await using var proxy = new TestProxy();
        Site.Resolver.AnswerPublic(name);
        Site.Host(name).Answer("/", async context =>
        {
            Site.Resolver.AnswerPrivate(name);
            await page(context);
        });

        var egress = Flint.Features.Fetching.Egress.Through(EgressProxies.At(proxy.Address));
        using var lease = await Pool.LeaseAsync(egress, new BrowserNewContextOptions(), Ct);

        // Act
        await RunAsync(lease, Site.Host(name).Url("/"));

        // Assert
        Site.Reached("parts").Should().BeEmpty();
        proxy.Requests.Should().ContainSingle();
        Site.Host(name).Paths.Should().Contain("/");
        IsRefused(lease, inside).Should().BeTrue();
    }

    // By the guard at the gateway, which has the address from Chrome and so without a dot at its end
    private static bool IsRefused(BrowserLease lease, Uri url)
    {
        var asked = new UriBuilder(url)
        {
            Host = url.Host.TrimEnd('.')
        };

        return lease.Session.FailureAt(asked.Uri)?.Error.Code is ErrorCode.BlockedAddress;
    }

    private static async Task RunAsync(BrowserLease lease, Uri url)
    {
        var page = await lease.Context.NewPageAsync();
        await page.GotoAsync(url.AbsoluteUri).WaitAsync(Ct);
        await page.WaitForFunctionAsync(Done).WaitAsync(Ct);
    }
}
