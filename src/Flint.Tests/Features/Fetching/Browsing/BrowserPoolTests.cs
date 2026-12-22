using System.Diagnostics;
using Flint.Features.Fetching;
using Flint.Features.Fetching.Browsing;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Assertions;
using Flint.Tests.Testing.Site;
using Microsoft.Playwright;

namespace Flint.Tests.Features.Fetching.Browsing;

public class BrowserPoolTests : BrowserPoolTestBase
{
    private const string Secret = "FLINT_POOL_TEST_SECRET";

    [Fact]
    public async Task Given_Several_Pages_They_Share_One_Chrome()
    {
        // Act
        using var first = await LeaseAsync();
        using var second = await LeaseAsync();

        // Assert
        second.Context.Should().NotBeSameAs(first.Context);
        second.Chrome.Should().BeSameAs(first.Chrome);
        second.Session.Password.Should().NotBe(first.Session.Password);
    }

    [Fact]
    public async Task Given_More_Requests_Than_Places_They_Wait_For_One()
    {
        // Arrange
        Browser.CurrentValue.MaxPages = 1;
        var first = await LeaseAsync();
        var waiting = LeaseAsync();

        // Act
        var isEarly = waiting.IsCompleted;
        first.Dispose();
        using var second = await waiting.WaitAsync(Ct);

        // Assert
        isEarly.Should().BeFalse();
        Pool.Places.Taken.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Caller_That_Gives_Up_While_Waiting_No_Place_Is_Lost()
    {
        // Arrange
        Browser.CurrentValue.MaxPages = 1;
        using var impatient = new CancellationTokenSource();
        var first = await LeaseAsync();
        var waiting = LeaseAsync(impatient.Token);

        // Act
        await impatient.CancelAsync();
        first.Dispose();
        using var next = await LeaseAsync();
        var giveUp = () => waiting;

        // Assert
        Pool.Places.Taken.Should().Be(1);
        await giveUp.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Given_A_Caller_That_Gives_Up_During_The_Start_The_Next_One_Uses_That_Chrome()
    {
        // Arrange
        using var impatient = new CancellationTokenSource();
        var starting = LeaseAsync(impatient.Token);

        // Act
        await impatient.CancelAsync();
        using var next = await LeaseAsync();
        var giveUp = () => starting;

        // Assert
        Pool.Places.Taken.Should().Be(1);
        Gateway.Sessions.Should().Be(1);
        await giveUp.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Given_Enough_Pages_A_Fresh_Chrome_Takes_Over_And_The_Old_One_Ends_With_Its_Last()
    {
        // Arrange
        Browser.CurrentValue.RecycleAfterPages = 1;
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var old = await LeaseAsync();

        // Act
        using var next = await LeaseAsync();
        var wasRunning = old.Chrome.Identity.IsRunning;
        var response = await OpenAsync(old, host.Url("/"));
        old.Dispose();
        await EndOf(old);

        // Assert
        wasRunning.Should().BeTrue();
        response!.Status.Should().Be(200);
        next.Chrome.Should().NotBeSameAs(old.Chrome);
        next.Chrome.Identity.IsRunning.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Chrome_That_Crashed_The_Next_Page_Gets_Another()
    {
        // Arrange
        using var lost = await LeaseAsync();
        var host = Site.NewHost().Answer("/", SiteAnswers.Held(new TaskCompletionSource().Task, SiteAnswers.Status(200)));
        var hanging = OpenAsync(lost, host.Url("/"));

        // Act
        Crash(lost);
        var load = () => hanging;
        await load.Should().ThrowAsync<PlaywrightException>();
        using var next = await LeaseAsync();

        // Assert
        lost.IsLost.Should().BeTrue();
        next.IsLost.Should().BeFalse();
        next.Chrome.Should().NotBeSameAs(lost.Chrome);
    }

    [Fact]
    public async Task Given_A_Chrome_That_Ends_While_It_Starts_The_Next_One_Takes_Its_Place()
    {
        // Arrange
        var log = new RetirementLog();
        var records = new DeadlyRecords(FolderOf("deadly"), log, Ct);
        var pool = PoolWith(TestChrome.Path, records, log);

        // Act
        using var lease = await pool
            .LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct)
            .WaitAsync(Timeouts.Fetch, Clock.Provider, Ct);

        var isLost = lease.IsLost;
        lease.Dispose();
        await pool.StopAsync(CancellationToken.None);

        // Assert
        isLost.Should().BeFalse();
        lease.Chrome.Identity.Should().NotBe(records.Killed);
    }

    // The moment between the end of Chrome and the word of it is short, so there are several rounds
    [Fact]
    public async Task Given_A_Chrome_That_Is_Gone_But_Still_Reads_Connected_The_Page_Hears_That_It_Is_Lost()
    {
        // Arrange
        var failures = new List<Exception>();

        // Act
        for (var round = 0; round < 6; round++)
        {
            using var lost = await LeaseAsync();
            Crash(lost);
            if (await FailureOfLeaseAsync() is { } failure) failures.Add(failure);
        }

        // Assert
        failures.Should().NotBeEmpty();
        failures.Should().AllBeOfType<BrowserLostException>();
    }

    [Fact]
    public async Task Given_A_Page_That_Can_Not_Be_Closed_Its_Chrome_Is_Killed()
    {
        // Arrange
        var frozen = await LeaseAsync();
        await FreezeAsync(frozen);

        // Act
        frozen.Dispose();
        await EndOf(frozen);
        using var next = await LeaseAsync();

        // Assert
        Pool.Places.Taken.Should().Be(1);
        next.Chrome.Should().NotBeSameAs(frozen.Chrome);
    }

    [Fact]
    public async Task Given_The_End_Of_The_Pool_No_Process_Is_Left()
    {
        // Arrange
        var before = ProcessTree.Descendants();
        var open = await LeaseAsync();
        (await LeaseAsync()).Dispose();
        var started = ProcessTree.Descendants().Except(before).ToList();

        // Act
        await Pool.StopAsync(Ct);
        await Task.WhenAll(started.Select(id => ProcessTree.WaitForEndAsync(id, Ct)));
        var lease = async () => { await LeaseAsync(); };

        // Assert
        started.Should().Contain(open.Chrome.Identity.Id);
        open.Chrome.Identity.IsRunning.Should().BeFalse();
        await lease.Assert.FailsWithAsync(ErrorCode.Internal);
    }

    [Fact]
    public async Task Given_A_Chrome_That_Does_Not_Start_The_Place_Is_Free_Again()
    {
        // Arrange
        var pool = PoolWith("/bin/false");
        var lease = async () => { await pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct); };

        // Act
        await lease.Assert.FailsWithAsync(ErrorCode.Internal);
        await lease.Assert.FailsWithAsync(ErrorCode.Internal);
        await pool.StopAsync(Ct);

        // Assert
        pool.Places.Taken.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Chrome_An_Ended_Flint_Left_Behind_The_Next_Start_Ends_It()
    {
        // Arrange
        using var left = Process.Start("sleep", "600");
        using var own = Process.Start("sleep", "600");
        var ended = ProcessIdentity.Of(left.Id) with { StartedAt = DateTimeOffset.UnixEpoch };
        await WriteRecordAsync(new ChromeRecord(ProcessIdentity.Of(left.Id), ended));
        await WriteRecordAsync(new ChromeRecord(ProcessIdentity.Of(own.Id), ProcessIdentity.Current));

        // Act
        await Pool.StartAsync(Ct);
        await left.WaitForExitAsync(Ct);
        var wasSpared = !own.HasExited;
        own.Kill();

        // Assert
        wasSpared.Should().BeTrue();
    }

    [Fact]
    public async Task The_Secrets_Of_Flint_Stay_Out_Of_Chrome()
    {
        // Arrange
        Environment.SetEnvironmentVariable(Secret, Pages.Secret);

        // Act
        using var lease = await LeaseAsync();
        var environment = await File.ReadAllTextAsync($"/proc/{lease.Chrome.Identity.Id}/environ", Ct);
        Environment.SetEnvironmentVariable(Secret, null);

        // Assert
        environment.Should().Contain("PATH=");
        environment.Should().NotContain(Secret);
    }

    private async Task<Exception?> FailureOfLeaseAsync()
    {
        try
        {
            using var lease = await LeaseAsync();
            return null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return exception;
        }
    }
}
