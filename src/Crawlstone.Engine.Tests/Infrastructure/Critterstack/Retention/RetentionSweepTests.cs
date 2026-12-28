using Crawlstone.Engine.Infrastructure.Critterstack.Retention;
using Crawlstone.Engine.Tests.Infrastructure.Critterstack.Retention.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Npgsql;

namespace Crawlstone.Engine.Tests.Infrastructure.Critterstack.Retention;

public class RetentionSweepTests : UnitTestBase
{
    private readonly FakeTimeProvider _clock = new();

    [Fact]
    public async Task Given_More_Rows_Than_A_Batch_It_Goes_On_Until_None_Is_Left()
    {
        // Arrange
        var retention = new ScriptedRetention(rows: 2 * RetentionSweep.MostAtOnce + 1);

        // Act
        await SweepOf(retention).SweepAsync(Ct);

        // Assert
        retention.Rows.Should().Be(0);
        retention.Batches.Should().HaveCount(3);
    }

    [Fact]
    public async Task Given_A_Table_That_Fails_The_Others_Are_Swept_All_The_Same()
    {
        // Arrange
        var broken = new ScriptedRetention(rows: 1, _ => throw new NpgsqlException("The table is gone"));
        var next = new ScriptedRetention(rows: 1);

        // Act
        await SweepOf(broken, next).SweepAsync(Ct);

        // Assert
        next.Rows.Should().Be(0);
    }

    [Fact]
    public async Task Given_Rows_So_Large_That_A_Batch_Runs_Out_Of_Time_Smaller_Ones_Delete_Them()
    {
        // Arrange
        var retention = new ScriptedRetention(rows: 25, most =>
        {
            if (most > 10) throw new NpgsqlException("Exception while reading", new TimeoutException());
        });

        // Act
        await SweepOf(retention).SweepAsync(Ct);

        // Assert
        retention.Rows.Should().Be(0);
        retention.Batches.Should().Equal(1_000, 100, 10, 10, 10);
    }

    [Fact]
    public async Task Given_A_Row_That_Alone_Runs_Out_Of_Time_The_Next_Table_Has_Its_Turn()
    {
        // Arrange
        var broken = new ScriptedRetention(
            rows: 1, _ => throw new NpgsqlException("Exception while reading", new TimeoutException()));
        var next = new ScriptedRetention(rows: 1);

        // Act
        await SweepOf(broken, next).SweepAsync(Ct);

        // Assert
        next.Rows.Should().Be(0);
        broken.Batches.Should().Equal(1_000, 100, 10, 1);
    }

    [Fact]
    public async Task Sweeps_Once_At_The_Start_And_Then_Every_Hour()
    {
        // Arrange
        using var swept = new SemaphoreSlim(0);
        var retention = new ScriptedRetention(rows: 0, _ => swept.Release());
        using var sweep = SweepOf(retention);

        // Act
        await sweep.StartAsync(Ct);
        await swept.WaitAsync(Ct);

        _clock.Advance(RetentionSweep.Interval);
        await swept.WaitAsync(Ct);
        await sweep.StopAsync(Ct);

        // Assert
        retention.Batches.Should().HaveCount(2);
    }

    private RetentionSweep SweepOf(params IRetention[] retentions) =>
        new(retentions, _clock, NullLogger<RetentionSweep>.Instance);
}
