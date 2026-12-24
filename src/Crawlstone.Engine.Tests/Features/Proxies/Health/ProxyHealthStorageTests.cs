using Crawlstone.Engine.Features.Proxies.Health;
using Crawlstone.Engine.Tests.Features.Proxies.Support;

namespace Crawlstone.Engine.Tests.Features.Proxies.Health;

public class ProxyHealthStorageTests(ProxiesFixture fixture) : ProxiesTestBase(fixture)
{
    [Fact]
    public async Task Given_Health_Left_Of_A_Removed_Proxy_It_Is_Dropped_Rather_Than_Tested()
    {
        // Arrange
        var removed = Guid.CreateVersion7(Now);
        await StoreRestedAsync(removed);
        SetTestPage();

        // Act
        var taken = await Service<ProxyHealthStorage>().TakeRestedAsync(1, Ct);
        await using var session = NewSession();
        var left = await session.LoadAsync<ProxyHealth>(removed, Ct);

        // Assert
        taken.Should().BeEmpty();
        left.Should().BeNull();
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(1, false)]
    public async Task Given_A_Test_Without_A_Result_Only_A_Rest_Begun_Before_It_Ends(int minutes, bool isResting)
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        await FailAsync(id, times: 3);
        var start = Now.AddMinutes(minutes);
        var check = new ProxyCheck(start, null, "The test page does not answer", TimeSpan.Zero);

        // Act
        await Service<ProxyHealthStorage>().EndRestAsync(id, check, start, Ct);

        // Assert
        var state = await StateOfAsync(id);
        state.Health!.IsResting.Should().Be(isResting);
        state.Health.LastCheck!.Passed.Should().BeNull();
    }

    private async Task StoreRestedAsync(Guid id)
    {
        var health = new ProxyHealth(id)
        {
            RestUntil = Now
        };

        await using var session = NewSession();
        session.Store(health);
        await session.SaveChangesAsync(Ct);
    }
}
