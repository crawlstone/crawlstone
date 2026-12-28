using Crawlstone.Engine.Scrape.Endpoints;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Proxies.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Npgsql;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets;

// The looks of the other tests of this folder, at secrets that are there
public class PlantedSecretTests(SecrecyFixture fixture) : SecrecyTestBase(fixture)
{
    [Fact]
    public void Given_A_Secret_In_The_Log_It_Is_A_Leak_Wherever_It_Stands()
    {
        // Act
        var planted = Host.Services.PlantInLog(Secrets.Token);

        // Assert
        string.Join('\n', Leaks).Should().ContainAll(planted);
    }

    [Fact]
    public void Given_A_Secret_In_A_Span_It_Is_A_Leak_Wherever_It_Stands()
    {
        // Act
        var planted = Planted.PlantInSpan(Secrets.Token);

        // Assert
        string.Join('\n', Leaks).Should().ContainAll(planted);
    }

    [Fact]
    public async Task Given_A_Secret_In_A_Table_Its_Row_Is_Found_In_Every_Form()
    {
        // Act
        var planted = await Host.Services.PlantInTableAsync(Secrets.Setting, Ct);
        var rows = await DatabaseText.WithAsync(Service<NpgsqlDataSource>(), [Secrets.Setting], Ct);

        // Assert
        rows.Should().HaveCount(planted);
    }

    [Fact]
    public async Task Given_A_Page_That_Says_What_Its_Address_Holds_The_Answer_And_The_Request_Log_Show_It()
    {
        // Arrange
        var site = Site.NewHost().Answer("/", SiteAnswers.Html($"<p>Zirbenholz aus Tirol, {Secrets.Unnamed}</p>"));
        var request = new
        {
            url = site.Url($"/?kunde={Secrets.Unnamed}")
        };

        // Act
        var (answer, record) = await PostAsync(PostScrapeEndpoint.Route, request, 200);
        var records = await RecordsAsync();

        // Assert
        answer.Should().ContainAny(Hidden);
        TextOf(record).Should().ContainAny(Hidden);
        records.Should().ContainMatch($"*{Secrets.Unnamed}*");
    }
}
