using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.Selection;
using Crawlstone.Engine.Proxies.ValueObjects;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Proxies.Selection;

public class ProxySelectorTests : UnitTestBase
{
    private const string Site = "shop.test";

    private static readonly TimeSpan Sticky = TimeSpan.FromMinutes(30);

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 2, 8, 0, 0, TimeSpan.Zero));

    private readonly ProxyActivity _activity;

    private readonly ProxyState _austrian;

    private readonly ProxyState _german;

    public ProxySelectorTests()
    {
        _activity = new ProxyActivity(_time);
        _austrian = ProxyIn("AT", "at.test");
        _german = ProxyIn("DE", "de.test");
    }

    [Fact]
    public void Given_A_Country_Its_Proxy_Is_Chosen_Though_It_Is_Busier()
    {
        // Arrange
        using var busy = _activity.Enter(_german.Proxy.Id);

        // Act
        var chosen = Choose(country: "de");

        // Assert
        chosen.Should().Be(_german.Proxy);
    }

    [Theory]
    [InlineData("FR")]
    [InlineData("not a country")]
    [InlineData(null)]
    public void Given_A_Country_Without_A_Proxy_Any_Other_Serves(string? country)
    {
        // Act
        var chosen = Choose(country);

        // Assert
        chosen.Should().NotBeNull();
    }

    [Fact]
    public void Given_Running_Requests_The_Proxy_With_Fewer_Is_Chosen()
    {
        // Arrange
        var first = _activity.Enter(_austrian.Proxy.Id);
        using var second = _activity.Enter(_austrian.Proxy.Id);
        using var other = _activity.Enter(_german.Proxy.Id);

        // Act
        var whileBusy = Choose();
        first.Dispose();
        first.Dispose();
        second.Dispose();
        var afterwards = Choose();

        // Assert
        whileBusy.Should().Be(_german.Proxy);
        afterwards.Should().Be(_austrian.Proxy);
    }

    [Fact]
    public void Given_Equal_Proxies_They_Take_Turns()
    {
        // Act
        var first = Choose()!;
        _activity.Choose(first.Id);
        var second = Choose();

        // Assert
        second.Should().NotBe(first);
    }

    [Theory]
    [InlineData(29, true)]
    [InlineData(30, false)]
    public void Given_A_Site_Fetched_Before_It_Keeps_Its_Proxy_For_A_While(int minutes, bool isSame)
    {
        // Arrange
        _activity.Stay(Site, _german.Proxy.Id);
        _activity.Choose(_german.Proxy.Id);
        _time.Advance(TimeSpan.FromMinutes(minutes));

        // Act
        var chosen = Choose();

        // Assert
        (chosen == _german.Proxy).Should().Be(isSame);
    }

    [Theory]
    [InlineData("at", "at.test")]
    [InlineData("fr", "de.test")]
    public void Given_A_Country_The_Site_S_Last_Proxy_Serves_Only_Without_One_There(string country, string expected)
    {
        // Arrange
        _activity.Stay(Site, _german.Proxy.Id);
        _activity.Choose(_german.Proxy.Id);

        // Act
        var chosen = Choose(country);

        // Assert
        chosen!.Host.Should().Be(expected);
    }

    [Fact]
    public void Given_A_Site_That_Turned_Its_Proxy_Away_Another_One_Serves()
    {
        // Arrange
        _activity.Stay(Site, _german.Proxy.Id);

        // Act
        var refused = Choose(refused: [_german.Proxy.Id]);
        var tried = Choose(excluded: [_german.Proxy.Id]);

        // Assert
        tried.Should().Be(_austrian.Proxy);
        refused.Should().Be(_austrian.Proxy);
    }

    [Fact]
    public void Given_Only_Resting_And_Disabled_Proxies_None_Is_Chosen()
    {
        // Arrange
        var resting = _german with
        {
            Health = new ProxyHealth(_german.Proxy.Id) { RestUntil = _time.GetUtcNow() }
        };

        var disabled = _austrian with
        {
            Proxy = _austrian.Proxy with { Enabled = false }
        };

        // Act
        var chosen = new ProxySelector(_activity)
            .Choose([resting, disabled], new ProxyWish(Site, null, []), new HashSet<Guid>(), Sticky);

        // Assert
        chosen.Should().BeNull();
    }

    private ProxyEndpoint? Choose(string? country = null, Guid[]? excluded = null, Guid[]? refused = null) =>
        new ProxySelector(_activity).Choose(
            [_austrian, _german],
            new ProxyWish(Site, country, excluded ?? []),
            (refused ?? []).ToHashSet(),
            Sticky);

    private ProxyState ProxyIn(string country, string host)
    {
        var proxy = new ProxyEndpoint(
            Id: Guid.CreateVersion7(_time.GetUtcNow()),
            Label: null,
            Scheme: ProxyScheme.Http,
            Host: host,
            Port: 8080,
            User: null,
            PasswordProtected: null,
            Country: country,
            Note: null,
            Enabled: true,
            AddedAt: _time.GetUtcNow());

        return new ProxyState(proxy, null);
    }
}
