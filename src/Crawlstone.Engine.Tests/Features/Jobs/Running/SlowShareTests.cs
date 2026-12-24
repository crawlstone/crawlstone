using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Running;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.Features.Jobs.Running;

public sealed class SlowShareTests : UnitTestBase, IDisposable
{
    private readonly OptionsMonitorStub<JobsOptions> _options = new(new JobsOptions { Workers = 4 });

    private readonly SlowShare _share;

    public SlowShareTests() => _share = new SlowShare(_options);

    [Fact]
    public async Task Lets_In_Half_As_Many_As_There_Are_Workers()
    {
        // Arrange
        var first = await _share.EnterAsync(Ct);
        using var second = await _share.EnterAsync(Ct);

        // Act
        var third = _share.EnterAsync(Ct);
        var held = _share.Held;
        first.Dispose();
        first.Dispose();
        await third.WaitAsync(Ct);

        // Assert
        held.Should().Be(2);
        _share.Held.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Single_Worker_Slow_Hosts_Get_It()
    {
        // Act
        _options.Change(new JobsOptions { Workers = 1 });
        using var place = await _share.EnterAsync(Ct).WaitAsync(Ct);

        // Assert
        _share.Held.Should().Be(1);
    }

    [Fact]
    public async Task Given_More_Workers_In_The_Settings_Who_Waits_Gets_In_At_Once()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 2 });
        using var first = await _share.EnterAsync(Ct);
        var second = _share.EnterAsync(Ct);

        // Act
        _options.Change(new JobsOptions { Workers = 4 });
        await second.WaitAsync(Ct);

        // Assert
        _share.Held.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Visit_That_Is_Cancelled_While_It_Waits_The_Next_One_Gets_Its_Place()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 2 });
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var first = await _share.EnterAsync(Ct);
        var cancelled = _share.EnterAsync(leaving.Token);
        var next = _share.EnterAsync(Ct);

        // Act
        await leaving.CancelAsync();
        first.Dispose();

        // Assert
        await next.WaitAsync(Ct);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
    }

    public void Dispose() => _share.Dispose();
}
