using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Fetch.Ladder;

public class LadderPlannerTests
{
    private static readonly FetchRequest Page = FetchRequests.Page(new Uri($"https://{SiteHosts.Shop}/"));

    [Theory]
    [InlineData(BrowserMode.Auto, ProxyUse.Auto, FetchRung.Http)]
    [InlineData(BrowserMode.Never, ProxyUse.Auto, FetchRung.Http)]
    [InlineData(BrowserMode.Always, ProxyUse.Auto, FetchRung.Browser)]
    [InlineData(BrowserMode.Auto, ProxyUse.Always, FetchRung.ProxyHttp)]
    [InlineData(BrowserMode.Always, ProxyUse.Always, FetchRung.ProxyBrowser)]
    public void The_Request_Decides_About_The_Start(BrowserMode mode, ProxyUse proxy, FetchRung expected) =>
        LadderPlanner.Next(Situation(mode, proxy)).Should().Be(expected);

    [Theory]
    [InlineData(BrowserMode.Auto, ProxyUse.Auto, FetchRung.ProxyBrowser, FetchRung.ProxyBrowser)]
    [InlineData(BrowserMode.Never, ProxyUse.Auto, FetchRung.Browser, FetchRung.Http)]
    [InlineData(BrowserMode.Auto, ProxyUse.Never, FetchRung.ProxyBrowser, FetchRung.Http)]
    [InlineData(BrowserMode.Always, ProxyUse.Auto, FetchRung.ProxyHttp, FetchRung.Browser)]
    public void Given_A_Remembered_Rung_It_Is_The_Start_Where_The_Request_Allows_It(
        BrowserMode mode, ProxyUse proxy, FetchRung remembered, FetchRung expected) =>
        LadderPlanner.Next(Situation(mode, proxy) with { Remembered = remembered }).Should().Be(expected);

    [Theory]
    [InlineData(StepResult.Ok, null)]
    [InlineData(StepResult.Blocked, FetchRung.Browser)]
    [InlineData(StepResult.BlockedFile, FetchRung.ProxyHttp)]
    [InlineData(StepResult.Empty, FetchRung.Browser)]
    [InlineData(StepResult.EmptyFile, null)]
    [InlineData(StepResult.NeedsScript, FetchRung.Browser)]
    [InlineData(StepResult.MayNeedScript, FetchRung.Browser)]
    [InlineData(StepResult.Broken, FetchRung.Browser)]
    [InlineData(StepResult.TimedOut, FetchRung.Browser)]
    [InlineData(StepResult.Unreachable, FetchRung.ProxyHttp)]
    [InlineData(StepResult.Final, null)]
    public void Given_A_Plain_Request_Its_Result_Decides_What_Follows(StepResult result, FetchRung? expected) =>
        NextAfter((FetchRung.Http, result)).Should().Be(expected);

    [Theory]
    [InlineData(StepResult.Ok, null)]
    [InlineData(StepResult.Blocked, FetchRung.ProxyBrowser)]
    [InlineData(StepResult.Broken, FetchRung.ProxyBrowser)]
    [InlineData(StepResult.TimedOut, FetchRung.ProxyBrowser)]
    [InlineData(StepResult.Empty, null)]
    [InlineData(StepResult.Download, FetchRung.Http)]
    [InlineData(StepResult.NoBrowser, FetchRung.Http)]
    [InlineData(StepResult.Final, null)]
    public void Given_A_Browser_Its_Result_Decides_What_Follows(StepResult result, FetchRung? expected) =>
        NextAfter((FetchRung.Browser, result)).Should().Be(expected);

    [Theory]
    [InlineData(FetchRung.Browser)]
    [InlineData(FetchRung.ProxyBrowser)]
    public void Given_An_Action_That_Has_Begun_Nothing_Follows_Whatever_The_Result(FetchRung rung)
    {
        // Arrange
        var request = Page with
        {
            Progress = new ActionProgress()
        };

        request.Progress.Begin("actions[0] (press)", 0, 1);

        var situations = Enum
            .GetValues<StepResult>()
            .Select(result => new LadderSituation(request, HasBrowser: true, HasProxy: true)
            {
                Steps = [new LadderStep(rung, result)]
            });

        // Act
        var next = situations.Select(LadderPlanner.Next);

        // Assert
        next.Should().OnlyContain(follows => follows == null);
    }

    [Theory]
    [InlineData(StepResult.Blocked, FetchRung.ProxyHttp)]
    [InlineData(StepResult.NeedsScript, FetchRung.Http)]
    public void Given_A_File_Behind_A_Page_The_First_Refusal_Decides_How_It_Is_Read(
        StepResult first, FetchRung expected) =>
        NextAfter((FetchRung.Http, first), (FetchRung.Browser, StepResult.Download)).Should().Be(expected);

    [Fact]
    public void Given_A_Refused_File_And_No_Proxy_The_Cookies_Of_The_Page_Are_Tried() =>
        LadderPlanner
            .Next(After((FetchRung.Http, StepResult.Blocked), (FetchRung.Browser, StepResult.Download)) with
            {
                HasProxy = false
            })
            .Should().Be(FetchRung.Http);

    [Fact]
    public void Given_A_Browser_That_Did_Not_Help_It_Has_No_Second_Turn() =>
        NextAfter(
                (FetchRung.Browser, StepResult.NoBrowser),
                (FetchRung.Http, StepResult.NeedsScript))
            .Should().BeNull();

    [Fact]
    public void Given_A_Refusal_Behind_A_Proxy_The_Browser_Gets_Two_Proxies()
    {
        // Act
        var second = NextAfter((FetchRung.ProxyBrowser, StepResult.Blocked));
        var third = NextAfter((FetchRung.ProxyBrowser, StepResult.Blocked), (FetchRung.ProxyBrowser, StepResult.Broken));

        // Assert
        third.Should().BeNull();
        second.Should().Be(FetchRung.ProxyBrowser);
    }

    [Theory]
    [InlineData(StepResult.Blocked)]
    [InlineData(StepResult.NeedsScript)]
    [InlineData(StepResult.MayNeedScript)]
    public void Given_The_Browser_Had_Its_Turn_A_Proxied_Request_Is_The_Last(StepResult result) =>
        NextAfter((FetchRung.Browser, StepResult.Download), (FetchRung.ProxyHttp, result)).Should().BeNull();

    [Fact]
    public void Given_A_Request_That_Wants_A_Proxy_Every_Rung_Is_Proxied()
    {
        // Arrange
        var situation = Situation(BrowserMode.Auto, ProxyUse.Always) with
        {
            Steps = [new LadderStep(FetchRung.ProxyHttp, StepResult.NeedsScript)]
        };

        // Act & Assert
        LadderPlanner.Next(situation).Should().Be(FetchRung.ProxyBrowser);
    }

    [Fact]
    public void Given_No_Browser_A_Refused_Page_Is_Tried_Through_A_Proxy() =>
        LadderPlanner
            .Next(After((FetchRung.Http, StepResult.Blocked)) with { HasBrowser = false })
            .Should().Be(FetchRung.ProxyHttp);

    [Fact]
    public void Given_Neither_Browser_Nor_Proxy_The_First_Answer_Is_The_Last() =>
        LadderPlanner
            .Next(After((FetchRung.Http, StepResult.Blocked)) with { HasBrowser = false, HasProxy = false })
            .Should().BeNull();

    [Fact]
    public void Given_A_Need_Only_A_Browser_Meets_A_Broken_One_Ends_The_Climb()
    {
        // Arrange
        var situation = Situation(BrowserMode.Always, ProxyUse.Auto) with
        {
            Steps = [new LadderStep(FetchRung.Browser, StepResult.NoBrowser)]
        };

        // Act & Assert
        LadderPlanner.Next(situation).Should().BeNull();
    }

    [Theory]
    [InlineData(2.9, null)]
    [InlineData(3, FetchRung.Browser)]
    public void Given_Little_Time_Nothing_New_Is_Started(double seconds, FetchRung? expected) =>
        LadderPlanner
            .Next(After((FetchRung.Http, StepResult.Blocked)) with { Remaining = TimeSpan.FromSeconds(seconds) })
            .Should().Be(expected);

    [Theory]
    [InlineData(FetchPurpose.Robots)]
    [InlineData(FetchPurpose.Sitemap)]
    public void Given_Something_That_Is_No_Page_There_Is_One_Attempt(FetchPurpose purpose)
    {
        // Arrange
        var situation = After((FetchRung.Http, StepResult.Broken));

        // Act & Assert
        LadderPlanner
            .Next(situation with { Request = Page with { Purpose = purpose } })
            .Should().BeNull();
    }

    [Theory]
    [InlineData(FetchRung.ProxyHttp)]
    [InlineData(FetchRung.ProxyBrowser)]
    public void Given_A_Dead_Proxy_The_Next_One_Takes_Its_Turn(FetchRung rung) =>
        NextAfter((FetchRung.Http, StepResult.Blocked), (rung, StepResult.ProxyDown)).Should().Be(rung);

    [Fact]
    public void Given_Three_Dead_Proxies_The_Climb_Ends()
    {
        // Arrange
        var dead = (FetchRung.ProxyHttp, StepResult.ProxyDown);

        // Act & Assert
        NextAfter((FetchRung.Http, StepResult.Unreachable), dead, dead, dead).Should().BeNull();
    }

    [Theory]
    [InlineData(ProxyUse.Auto, FetchRung.Http)]
    [InlineData(ProxyUse.Always, null)]
    public void Given_Only_Dead_Proxies_The_Site_Is_Asked_Directly_Where_Allowed(ProxyUse proxy, FetchRung? expected)
    {
        // Arrange
        var situation = Situation(BrowserMode.Auto, proxy) with
        {
            HasProxy = false,
            Steps = [new LadderStep(FetchRung.ProxyHttp, StepResult.ProxyDown)]
        };

        // Act & Assert
        LadderPlanner.Next(situation).Should().Be(expected);
    }

    [Theory]
    [InlineData(StepResult.BlockedFile)]
    [InlineData(StepResult.Unreachable)]
    public void Given_A_Proxy_That_Does_Not_Get_Through_One_More_Is_Asked(StepResult result)
    {
        // Act
        var second = NextAfter((FetchRung.Http, result), (FetchRung.ProxyHttp, result));
        var third = NextAfter((FetchRung.Http, result), (FetchRung.ProxyHttp, result), (FetchRung.ProxyHttp, result));

        // Assert
        third.Should().BeNull();
        second.Should().Be(FetchRung.ProxyHttp);
    }

    private static FetchRung? NextAfter(params (FetchRung Rung, StepResult Result)[] steps) =>
        LadderPlanner.Next(After(steps));

    private static LadderSituation After(params (FetchRung Rung, StepResult Result)[] steps) =>
        Situation(BrowserMode.Auto, ProxyUse.Auto) with
        {
            Steps = [.. steps.Select(step => new LadderStep(step.Rung, step.Result))]
        };

    private static LadderSituation Situation(BrowserMode mode, ProxyUse proxy)
    {
        var request = Page with
        {
            Proxy = proxy,
            Needs = FetchNeeds.Plain with { Mode = mode }
        };

        return new LadderSituation(request, HasBrowser: true, HasProxy: true);
    }
}
