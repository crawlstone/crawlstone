using Flint.Features.Fetching;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Assertions;
using Flint.Tests.Testing.Security;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Fetching.Http;

public class PoolProxyTests : NetworkTestBase
{
    public static TheoryData<string> Refused => RefusedHosts.All;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Proxy_Of_The_Pool_The_Request_Goes_Through_It(bool isSecure)
    {
        // Arrange
        await using var proxy = new TestProxy("flint", Pages.Secret);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var egress = Egress.Through(new EgressProxy(proxy.Address, "flint", Pages.Secret));
        var visit = VisitTo(isSecure ? host.SecureUrl("/") : host.Url("/"), egress) with
        {
            SkipTls = true
        };

        // Act
        var answer = await FollowerBehind(systemProxy: null).FollowAsync(visit, EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(200);
        proxy.Requests[^1].Should().StartWith(isSecure ? "CONNECT" : $"GET {host.Url("/")}");
    }

    [Fact]
    public async Task Given_An_Open_Tunnel_Another_Password_Does_Not_Get_To_Use_It()
    {
        // Arrange
        await using var proxy = new TestProxy("flint", Pages.Secret);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var follower = FollowerBehind(systemProxy: null);
        var right = Egress.Through(new EgressProxy(proxy.Address, "flint", Pages.Secret));
        var wrong = Egress.Through(new EgressProxy(proxy.Address, "flint", "wrong"));
        var insecure = VisitTo(host.SecureUrl("/"), right) with
        {
            SkipTls = true
        };

        await follower.FollowAsync(insecure, EnterFreely, Ct);
        var fetch = () => follower.FollowAsync(insecure with { Egress = wrong }, EnterFreely, Ct) as Task;

        // Act
        await fetch.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        host.Requests.Should().ContainSingle();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Proxy_That_Refuses_The_Password_The_Fetch_Fails(bool isSecure)
    {
        // Arrange
        await using var proxy = new TestProxy("flint", Pages.Secret);
        var host = Site.NewHost();
        var egress = Egress.Through(new EgressProxy(proxy.Address, "flint", "wrong"));
        var url = isSecure ? host.SecureUrl("/") : host.Url("/");
        var follower = FollowerBehind(systemProxy: null);
        var fetch = () => follower.FollowAsync(VisitTo(url, egress), EnterFreely, Ct) as Task;

        // Act & Assert
        await fetch.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
    }

    [Fact]
    public async Task Given_A_Private_Proxy_Behind_A_System_Proxy_It_Is_Dialed_Directly()
    {
        // Arrange
        await using var system = new TestProxy();
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var egress = Egress.Through(new EgressProxy(proxy.Address, null, null));

        // Act
        await FollowerBehind(system.Address).FollowAsync(VisitTo(host.Url("/"), egress), EnterFreely, Ct);

        // Assert
        proxy.Requests.Should().ContainSingle();
        system.Requests.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task Given_A_Refused_Host_A_Proxy_Of_The_Pool_Is_Not_Asked(string host)
    {
        // Arrange
        await using var proxy = new TestProxy();
        var egress = Egress.Through(new EgressProxy(proxy.Address, null, null));
        var follower = FollowerBehind(systemProxy: null);
        var visit = VisitTo(new Uri($"http://{host}:{Site.Port}/"), egress);
        var fetch = () => follower.FollowAsync(visit, EnterFreely, Ct) as Task;

        // Act
        await fetch.Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        proxy.Requests.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Proxy_With_A_Password_Its_Text_Does_Not_Show_It()
    {
        // Arrange
        var egress = Egress.Through(new EgressProxy(new Uri("http://proxy.example:3128"), "flint", Pages.Secret));

        // Act
        var text = egress.ToString();

        // Assert
        text.Should().NotContain(Pages.Secret);
        text.Should().Contain("proxy.example:3128");
    }
}
