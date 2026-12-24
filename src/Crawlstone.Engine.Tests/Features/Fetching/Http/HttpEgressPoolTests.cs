using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Http;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Fetching.Http;

public class HttpEgressPoolTests : NetworkTestBase
{
    private static readonly Uri Proxy = new("http://proxy.example:3128");

    private readonly FakeTimeProvider _time = new();

    private HttpEgressPool Pool => field ??= NewPool();

    [Fact]
    public void Given_The_Same_Way_Out_Its_Handler_Is_Shared()
    {
        // Arrange
        using var first = Pool.Rent(Egress.Direct, skipTls: false);

        // Act
        using var second = Pool.Rent(Egress.Direct, skipTls: false);

        // Assert
        Pool.Count.Should().Be(1);
    }

    [Fact]
    public void Given_Ways_Out_That_Differ_In_Anything_Each_Has_Its_Own_Handler()
    {
        // Act
        Rent(Egress.Direct, skipTls: false);
        Rent(Egress.Direct, skipTls: true);
        Rent(Egress.Through(new EgressProxy(Proxy, "a", "1")), skipTls: false);
        Rent(Egress.Through(new EgressProxy(Proxy, "a", "2")), skipTls: false);
        Rent(Egress.Through(new EgressProxy(Proxy, "b", "1")), skipTls: false);

        // Assert
        Pool.Count.Should().Be(5);
    }

    [Fact]
    public void Given_An_Idle_Handler_It_Is_Closed_After_Ten_Minutes_And_One_In_Use_Is_Not()
    {
        // Arrange
        using var busy = Pool.Rent(Egress.Direct, skipTls: false);
        Rent(Egress.Direct, skipTls: true);

        // Act
        _time.Advance(TimeSpan.FromMinutes(9));
        var before = Pool.Count;
        _time.Advance(TimeSpan.FromMinutes(20));
        var after = Pool.Count;

        // Assert
        after.Should().Be(1);
        before.Should().Be(2);
    }

    private HttpEgressPool NewPool()
    {
        var clock = new NetworkClock(_time);

        return PoolBehind(NetworkBehind(systemProxy: null, clock), clock);
    }

    private void Rent(Egress egress, bool skipTls) => Pool.Rent(egress, skipTls).Dispose();
}
