using Crawlstone.Engine.Audit.Entries;
using Crawlstone.Engine.Audit.Log;
using Crawlstone.Engine.Tests.Proxies.Support;

namespace Crawlstone.Engine.Tests.Proxies.Events;

public class ProxiesAuditSourceTests(ProxiesFixture fixture) : ProxiesTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Proxys_Whole_Life_Every_Change_Is_An_Entry_Of_Its_Member()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        MomentPasses();
        await ChangeAsync(id, Proxy.Details.Updated);
        MomentPasses();
        await Proxies.DisableAsync(id, Member, Ct);
        MomentPasses();
        await Proxies.EnableAsync(id, Member, Ct);
        MomentPasses();
        await Proxies.RemoveAsync(id, Member, Ct);

        // Act
        var entries = await MineAsync();

        // Assert
        entries.Should().OnlyContain(entry => entry.Area == "Proxies");
        entries
            .Select(entry => entry.Action)
            .Should().Equal(
                "removed the proxy Proxy two",
                "enabled the proxy Proxy two",
                "disabled the proxy Proxy two",
                "changed the proxy Proxy one",
                "added the proxy Proxy one");
    }

    [Fact]
    public async Task Given_Another_Login_The_Entry_Says_Only_That_It_Changed()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        var changed = Proxy.Details.Default with
        {
            Label = null,
            User = Proxy.User,
            Password = Proxy.Password
        };

        MomentPasses();
        await ChangeAsync(id, changed);

        // Act
        var entries = await MineAsync();

        // Assert
        entries[0].Changes.Should().Equal(
            new AuditChange("Name", "Proxy one", null),
            new AuditChange("User", null, null, IsSecret: true),
            new AuditChange("Password", null, null, IsSecret: true));
    }

    private Task<IReadOnlyList<AuditEntry>> MineAsync()
    {
        var filter = new AuditFilter
        {
            Actor = Proxy.Member
        };

        return Service<AuditLog>().ListAsync(filter, after: null, count: 10, Ct);
    }
}
