using System.Text;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Mapping;
using Crawlstone.Engine.Features.Mapping.Sitemaps;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Tests.Features.Mapping.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Mapping.Sitemaps;

public class SitemapCacheTests(MappingFixture fixture) : MappingTestBase(fixture)
{
    private SitemapCache Cache => Host.Services.GetRequiredService<SitemapCache>();

    [Fact]
    public async Task Given_A_Sitemap_Read_Before_The_Next_Map_Asks_For_It_Only_Without_The_Cache()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/sitemap.xml", SiteAnswers.InTurn(SitemapAnswers.Of("/old"), SitemapAnswers.Of("/new")));
        var request = RequestOf(host) with
        {
            Sitemap = SitemapMode.Only
        };

        // Act
        var first = await MapAsync(request);
        var second = await MapAsync(request);
        var fresh = await MapAsync(request with { UseCache = false });
        var last = await MapAsync(request);

        // Assert
        PathsOf(first).Should().Equal("/old");
        PathsOf(second).Should().Equal("/old");
        PathsOf(fresh).Should().Equal("/new");
        PathsOf(last).Should().Equal("/new");
        host.Paths.Count(path => path == "/sitemap.xml").Should().Be(2);
    }

    [Fact]
    public async Task Given_A_File_From_Elsewhere_Its_Addresses_Stay_Relative_To_That_Place()
    {
        // Arrange
        var file = Address();
        await StoreAsync(file, new Uri("https://b.example/maps/x.xml"), "<urlset><url><loc>1</loc></url></urlset>");

        // Act
        var found = await FindAsync(file);

        // Assert
        found!.Pages[0].Url.Should().Be(new Uri("https://b.example/maps/1"));
    }

    [Theory]
    [InlineData("<urlset/>")]
    [InlineData("<urlset><url><loc>/1</loc></url>")]
    public async Task Given_A_File_That_Is_Empty_Or_Cut_Off_It_Is_Not_Kept(string content)
    {
        // Arrange
        var file = Address();
        await StoreAsync(file, file, content);

        // Act
        var found = await FindAsync(file);

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_File_That_Is_Written_Anew_The_Body_Before_Is_Gone()
    {
        // Arrange
        var file = Address();
        await StoreAsync(file, file, "<urlset><url><loc>/1</loc></url></urlset>");
        var before = await EntryOfAsync(file);

        // Act
        await StoreAsync(file, file, "<urlset><url><loc>/2</loc></url></urlset>");
        var after = await EntryOfAsync(file);
        await using var old = await Blobs.OpenAsync(before.BodyBlob, Ct);
        await using var current = await Blobs.OpenAsync(after.BodyBlob, Ct);

        // Assert
        old.Should().BeNull();
        current.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_An_Entry_Whose_Time_Is_Over_It_Is_Not_Taken()
    {
        // Arrange
        var file = Address();
        await StoreAsync(file, file, "<urlset><url><loc>/1</loc></url></urlset>");

        var entry = await EntryOfAsync(file);
        await using var session = NewSession();
        session.Store(entry with { ExpiresAt = Fixture.Clock.GetUtcNow() });
        await session.SaveChangesAsync(Ct);

        // Act
        var found = await FindAsync(file);

        // Assert
        entry.ExpiresAt.Should().Be(Fixture.Clock.GetUtcNow().AddHours(24));
        found.Should().BeNull();
    }

    private IBlobStore Blobs => Host.Services.GetRequiredService<IBlobStore>();

    private async Task<SitemapEntry> EntryOfAsync(Uri file)
    {
        await using var session = NewSession();
        var entries = await session.Query<SitemapEntry>().ToListAsync(Ct);

        return entries.Single(entry => entry.FinalUrl == file);
    }

    private Uri Address() => new($"https://a.example/{Mapping.Secret}.xml");

    private Task<SitemapFile?> FindAsync(Uri file) => Cache.FindAsync(file, SitemapCaching.ReadAndWrite, Ct);

    private Task StoreAsync(Uri file, Uri finalUrl, string content)
    {
        var body = Encoding.UTF8.GetBytes(content);
        var page = new FetchedPage(
            RequestedUrl: file,
            FinalUrl: finalUrl,
            StatusCode: 200,
            ContentType: "application/xml",
            Headers: new Dictionary<string, string>(),
            Body: body,
            DeclaredEncoding: null,
            IsRendered: false,
            Screenshot: null,
            Actions: null);

        return Cache.StoreAsync(file, page, SitemapParser.Parse(body, finalUrl), SitemapCaching.Write, Ct);
    }
}
