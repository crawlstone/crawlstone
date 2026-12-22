using Flint.Features.Proxies.Health;
using Flint.Tests.Features.Proxies.Support;

namespace Flint.Tests.Features.Proxies.Health;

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
