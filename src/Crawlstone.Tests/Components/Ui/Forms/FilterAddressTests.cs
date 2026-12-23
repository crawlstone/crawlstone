using Crawlstone.Components.Ui.Forms;
using Crawlstone.Tests.Testing.Components;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Ui.Forms;

public class FilterAddressTests : UnitTestBase
{
    private readonly FakeTimeProvider _time = new();

    [Fact]
    public async Task Sets_One_Filter_And_Keeps_The_Others()
    {
        // Arrange
        var browser = new SlowNavigation("/jobs?status=failed");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);

        // Act
        await AfterAsync(browser, address.SetAsync("kind", "Crawl"));

        // Assert
        browser.Shown.Should().Be("/jobs?status=failed&kind=Crawl");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Given_An_Empty_Value_The_Filter_Goes(string? value)
    {
        // Arrange
        var browser = new SlowNavigation("/jobs?status=failed&kind=Crawl");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);

        // Act
        await AfterAsync(browser, address.SetAsync("kind", value));

        // Assert
        browser.Shown.Should().Be("/jobs?status=failed");
    }

    [Fact]
    public async Task Given_Filters_Just_Cleared_The_Next_One_Does_Not_Bring_Them_Back()
    {
        // Arrange
        var browser = new SlowNavigation("/jobs?status=failed&kind=Crawl&range=all");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        var cleared = address.ClearAsync("status", "kind");

        // Act
        await AfterAsync(browser, cleared, address.SetAsync("q", "docs"));

        // Assert
        browser.Shown.Should().Be("/jobs?range=all&q=docs");
    }

    [Fact]
    public async Task Given_Two_Fields_Filled_Within_A_Round_Trip_Both_Filter()
    {
        // Arrange
        var browser = new SlowNavigation("/request-log");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        var host = address.SetAsync("host", "aa");
        browser.Deliver();

        // Act
        await AfterAsync(browser, host, address.SetAsync("q", "bb"));

        // Assert
        browser.Shown.Should().Be("/request-log?host=aa&q=bb");
    }

    [Fact]
    public async Task Given_One_Of_Two_Changes_Told_The_Next_One_Builds_On_The_Second()
    {
        // Arrange
        var browser = new SlowNavigation("/jobs");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        var first = address.SetAsync("status", "failed");
        browser.Deliver();
        var second = address.SetAsync("status", null);

        // Act
        await AfterAsync(browser, first, second, address.SetAsync("kind", "Crawl"));

        // Assert
        browser.Shown.Should().Be("/jobs?kind=Crawl");
    }

    [Fact]
    public async Task Given_A_Link_To_Another_Page_First_Nobody_Is_Led_Back()
    {
        // Arrange
        var browser = new SlowNavigation("/request-log");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        browser.PressLink("/jobs");

        // Act
        await AfterAsync(browser, address.SetAsync("q", "shop"), address.SetAsync("host", "docs"));

        // Assert
        browser.Shown.Should().Be("/jobs");
    }

    [Fact]
    public async Task Given_A_Link_To_The_Same_Page_First_The_Filter_Goes_On_Top()
    {
        // Arrange
        var browser = new SlowNavigation("/request-log?outcome=failed");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        browser.PressLink("/request-log?kind=search");

        // Act
        await AfterAsync(browser, address.SetAsync("q", "shop"), address.SetAsync("host", "docs"));

        // Assert
        browser.Shown.Should().Be("/request-log?kind=search&q=shop&host=docs");
    }

    [Fact]
    public async Task Given_A_Refusal_Where_Nothing_Else_Came_First_It_Is_Asked_Again()
    {
        // Arrange
        var browser = new SlowNavigation("/settings/fetching") { Refusals = 2 };
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        var change = address.SetAsync("q", "retry");

        // Act
        await AfterAsync(browser, change);

        // Assert
        browser.Shown.Should().Be("/settings/fetching?q=retry");
        (await change).Should().BeTrue();
    }

    [Theory]
    [InlineData("/settings/proxies", 0)]
    [InlineData("/settings/fetching", 100)]
    public async Task Given_No_Way_To_Make_A_Change_It_Says_That_It_Gave_Up(string shown, int refusals)
    {
        // Arrange
        var browser = new SlowNavigation("/settings/fetching") { Refusals = refusals };
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        browser.PressLink(shown);
        var change = address.SetAsync("q", "retry");

        // Act
        await AfterAsync(browser, change);

        // Assert
        browser.Shown.Should().Be(shown);
        (await change).Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Link_The_Page_Heard_Of_The_Next_Filter_Builds_On_It()
    {
        // Arrange
        var browser = new SlowNavigation("/jobs?status=failed");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        browser.PressLink("/jobs?key=1");
        browser.DeliverAll();

        // Act
        await AfterAsync(browser, address.SetAsync("kind", "Crawl"));

        // Assert
        browser.Shown.Should().Be("/jobs?key=1&kind=Crawl");
    }

    [Fact]
    public async Task Given_The_Filter_It_Has_Already_Nothing_Is_Asked()
    {
        // Arrange
        var browser = new SlowNavigation("/jobs?kind=Crawl");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);

        // Act
        await address.SetAsync("kind", "Crawl");

        // Assert
        browser.IsQuiet.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Change_The_Line_Lost_The_Next_One_Filters()
    {
        // Arrange
        var browser = new SlowNavigation("/request-log");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        _ = address.SetAsync("q", "shop");
        browser.LoseEverything();

        // Act
        await AfterAsync(browser, address.SetAsync("host", "docs"));

        // Assert
        browser.Shown.Should().Be("/request-log?host=docs");
    }

    [Fact]
    public async Task Given_A_Change_The_Line_Lost_It_Is_Given_Up_And_Never_Made_Later()
    {
        // Arrange
        var browser = new SlowNavigation("/request-log");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        var lost = address.SetAsync("q", "shop");
        browser.LoseEverything();

        // Act
        _time.Advance(TimeSpan.FromSeconds(12));

        // Assert
        (await lost.WaitAsync(Timeouts.Render, TimeProvider.System, Ct)).Should().BeFalse();
        address.Latest.Should().EndWith("/request-log");
        browser.IsQuiet.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Clear_The_Line_Lost_The_Next_Press_Clears()
    {
        // Arrange
        var browser = new SlowNavigation("/request-log?outcome=failed");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        _ = address.ClearAsync("outcome");
        browser.LoseEverything();
        var again = address.ClearAsync("outcome");

        // Act
        await AfterAsync(browser, again);

        // Assert
        browser.Shown.Should().Be("/request-log");
        (await again).Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Lost_Clear_The_Same_Change_Is_Not_Told_As_Made_Before_It_Is()
    {
        // Arrange
        var browser = new SlowNavigation("/request-log?outcome=failed");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        _ = address.ClearAsync("outcome");
        var again = address.ClearAsync("outcome");
        browser.LoseEverything();
        var isDone = again.IsCompleted;

        // Act
        _time.Advance(TimeSpan.FromSeconds(12));

        // Assert
        isDone.Should().BeFalse();
        (await again.WaitAsync(Timeouts.Render, TimeProvider.System, Ct)).Should().BeFalse();
    }

    [Fact]
    public async Task Given_Two_Lost_Changes_The_Second_One_Given_Up_Leaves_The_New_Script_Alone()
    {
        // Arrange
        var browser = new SlowNavigation("/request-log");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        var first = address.SetAsync("q", "shop");
        _time.Advance(TimeSpan.FromSeconds(1));
        var second = address.SetAsync("host", "docs");
        browser.LoseEverything();
        browser.IsScriptSlow = true;
        _time.Advance(TimeSpan.FromSeconds(11));
        await first.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);
        var third = address.SetAsync("kind", "search");
        _time.Advance(TimeSpan.FromSeconds(1));
        await second.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

        // Act
        browser.PressLink("/jobs");
        await AfterAsync(browser, third);

        // Assert
        browser.Shown.Should().Be("/jobs");
    }

    [Fact]
    public async Task Goes_To_Another_Page()
    {
        // Arrange
        var browser = new SlowNavigation("/jobs/1");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);

        // Act
        await AfterAsync(browser, address.GoToAsync("/jobs/2"));

        // Assert
        browser.Shown.Should().Be("/jobs/2");
    }

    [Fact]
    public async Task Given_Somebody_Who_Has_Gone_On_It_Leads_Nowhere()
    {
        // Arrange
        var browser = new SlowNavigation("/jobs/1");
        await using var address = new FilterAddress(browser, browser.Scripts, _time);
        browser.PressLink("/proxies");
        var going = address.GoToAsync("/jobs/2");

        // Act
        await AfterAsync(browser, going);

        // Assert
        browser.Shown.Should().Be("/proxies");
        (await going).Should().BeFalse();
    }

    private static async Task AfterAsync(SlowNavigation browser, params Task[] changes)
    {
        browser.DeliverAll();
        await Task.WhenAll(changes).WaitAsync(Timeouts.Render, TimeProvider.System, Ct);
    }
}
