using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Importing;
using Crawlstone.Engine.Tests.Features.Proxies.Support;

namespace Crawlstone.Engine.Tests.Features.Proxies;

public class ImportProxiesTests(ProxiesFixture fixture) : ProxiesTestBase(fixture)
{
    // Every tenth line is broken, every hundredth repeats an earlier one
    private static readonly string LongList = string.Join('\n', Enumerable.Range(1, 5_000).Select(LineOf));

    [Fact]
    public async Task Given_A_Preview_Nothing_Is_Added()
    {
        // Act
        var preview = await Proxies.PreviewAsync(ProxyList.Parse("one.test:80\ntwo.test:80"), Ct);

        // Assert
        var states = await Proxies.ListAsync(Ct);
        states.Should().BeEmpty();
        preview.New.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_Five_Thousand_Lines_With_Bad_Ones_The_Good_Ones_Are_Added()
    {
        // Act
        var import = await Proxies.ImportAsync(ProxyList.Parse(LongList), Member, Ct);

        // Assert
        var states = await Proxies.ListAsync(Ct);
        states.Should().HaveCount(4_451);
        import.New.Should().HaveCount(4_451);
        import.Problems.Should().HaveCount(549);
    }

    [Fact]
    public async Task Given_The_Same_List_Again_Nothing_Is_Added()
    {
        // Arrange
        var list = ProxyList.Parse("one.test:80:anna:secret\ntwo.test:80");
        await Proxies.ImportAsync(list, Member, Ct);

        // Act
        var again = await OtherProxies.ImportAsync(list, Member, Ct);

        // Assert
        again.New.Should().BeEmpty();
        again.Problems.Should().HaveCount(2);
    }

    private static string LineOf(int number) =>
        (number % 10, number % 100) switch
        {
            (0, _) => $"no proxy {number}",
            (_, 99) => "10.0.0.1:8080:user:other",
            _ => $"10.{number / 250}.{number % 250}.1:8080:user:password-{number}"
        };
}
