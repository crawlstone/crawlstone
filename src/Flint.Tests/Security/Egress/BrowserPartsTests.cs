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
    public async Task Given_A_Site_That_Redirects_Its_Parts_Inside_The_Network_None_Gets_There()
    {
        // Arrange
        var host = Site.NewHost();
        var parts = host.RedirectingTo(Site.AllInside("parts"));
        host.Answer("/", SiteAnswers.Html(LoadingPages.Loading(parts)));
        using var lease = await LeaseAsync();

        // Act
        await RunAsync(lease, host.Url("/"));

        // Assert
        Site.Reached("parts").Should().BeEmpty();
        host.PathsIn("to").Count().Should().Be((parts.Count * LoadingPages.Ways) + LoadingPages.Sockets);
    }

    [Fact]
    public async Task Given_A_Name_With_A_Private_Address_No_Part_Gets_There()
    {
        // Arrange
        const string name = "parts.example";
        var inside = Site.InsideAt(name, "parts");
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(LoadingPages.Loading(inside)));
        Site.Resolver.AnswerPrivate(name);
        using var lease = await LeaseAsync();

        // Act
        await RunAsync(lease, host.Url("/"));

        // Assert
        Site.Reached("parts").Should().BeEmpty();
        Site.Resolver.CountOf(name).Should().BeGreaterThanOrEqualTo(LoadingPages.Ways + 1);
        lease.Session.FailureAt(inside)!.Error.Code.Should().Be(ErrorCode.BlockedAddress);
    }

    [Fact]
    public async Task Given_A_Page_Whose_Own_Name_Turns_Private_Its_Parts_Do_Not_Get_There()
    {
        // Arrange
        const string name = "rebound.example";
        var inside = Site.InsideAt(name, "parts");
        var page = SiteAnswers.Html(LoadingPages.Loading(inside));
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
        Site.Host(name).Paths.Should().Contain("/");
        Site.Reached("parts").Should().BeEmpty();
        proxy.Requests.Should().ContainSingle();
    }

    private static async Task RunAsync(BrowserLease lease, Uri url)
    {
        var page = await lease.Context.NewPageAsync();
        await page.GotoAsync(url.AbsoluteUri).WaitAsync(Ct);
        await page.WaitForFunctionAsync(Done).WaitAsync(Ct);
    }
}
