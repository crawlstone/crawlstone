using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Settings.Changes;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Engine.Settings.Storage;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using Crawlstone.Engine.Tests.Settings.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Crawlstone.Engine.Tests.Settings.Changes;

// What an instance does with the stored settings as it starts and runs
public class StoredSettingsTests(SettingsFixture fixture) : SettingsTestBase(fixture)
{
    private readonly SettingsFixture _fixture = fixture;

    [Fact]
    public async Task A_Starting_Instance_Has_The_Stored_Values()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Act
        await using var instance = await StartInstanceAsync();

        // Assert
        instance.Options<SampleOptions>().Delay.Should().Be($"{Settings.Delay.Default}");
    }

    [Fact]
    public async Task Given_Stored_Values_Not_Accepted_The_App_Starts_On_The_Configured_Ones_And_Says_So()
    {
        // Arrange
        using var recorder = new FullLog();
        await GivenStored(SampleOptions.DelayPath, $"{Settings.Delay.Invalid}");
        await GivenStored(SampleOptions.UrlPath, "https://other.example/");

        // Act
        await using var instance = await StartInstanceAsync(recorder);
        var state = await StateOnAsync(instance);

        // Assert
        state.Problem.Should().Be(SettingProblem.NoLongerAccepted);
        instance.Options<SampleOptions>().Delay.Should().Be("250");
        instance.Options<SampleOptions>().Url.Should().Be("https://sample.example/");
        recorder.Lines.Should().ContainSingle(line =>
            line.StartsWith("Error ")
            && line.Contains($"The stored settings of {SampleOptions.Section} are not accepted"));
    }

    [Fact]
    public async Task Given_A_Stored_Number_That_Is_None_The_App_Starts_On_The_Configured_Values()
    {
        // Arrange
        await GivenStored($"{SampleOptions.Section}:{nameof(SampleOptions.Count)}", "many");

        // Act
        await using var instance = await StartInstanceAsync();
        var state = await StateOnAsync(instance);

        // Assert
        state.Problem.Should().Be(SettingProblem.NoLongerAccepted);
        instance.Options<SampleOptions>().Count.Should().Be(5);
    }

    [Fact]
    public async Task Given_A_Setting_That_Is_Not_Editable_The_Stored_Value_Has_No_Effect_And_The_Log_Says_So()
    {
        // Arrange
        using var recorder = new FullLog();
        await GivenStored("Sample:Fixed", "2");

        // Act
        await using var instance = await StartInstanceAsync(recorder);

        // Assert
        instance.Options<SampleOptions>().Fixed.Should().Be(1);
        recorder.Lines.Should().ContainSingle(line => line.Contains("The stored setting Sample:Fixed has no effect"));
    }

    [Fact]
    public async Task Given_A_Setting_This_Release_No_Longer_Has_The_App_Starts()
    {
        // Arrange
        await GivenStored("Sample:Removed", "1");

        // Act
        await using var instance = await StartInstanceAsync();

        // Assert
        instance.Options<SampleOptions>().Delay.Should().Be("250");
    }

    [Fact]
    public async Task Given_A_Change_While_An_Instance_Starts_It_Ends_Up_With_It()
    {
        // Act
        var starting = StartInstanceAsync();
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");
        await using var instance = await starting;

        // Assert
        await instance.WaitForOptionsAsync<SampleOptions>(options => options.Delay == $"{Settings.Delay.Default}", Ct);
    }

    [Fact]
    public async Task A_Listener_Reloads_As_Soon_As_It_Listens()
    {
        // Arrange
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var storage = Host.Services.GetRequiredService<SettingsStorage>();
        var reloaded = new TaskCompletionSource();

        // Act
        var listening = storage.ListenAsync(ReloadAsync, SettingsFixture.NoHeartbeat, stopping.Token);
        await reloaded.Task.WaitAsync(Ct);
        await stopping.CancelAsync();

        // Assert
        await listening.Awaiting(task => task).Should().ThrowAsync<OperationCanceledException>();

        Task ReloadAsync(CancellationToken cancellationToken)
        {
            reloaded.TrySetResult();
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Given_A_Change_Right_After_The_First_Load_The_Listener_Hears_It()
    {
        // Arrange
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var storage = Host.Services.GetRequiredService<SettingsStorage>();
        var heard = new TaskCompletionSource();
        var calls = 0;

        // Act
        var listening = storage.ListenAsync(ReloadAsync, SettingsFixture.NoHeartbeat, stopping.Token);
        await heard.Task.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        await stopping.CancelAsync();

        // Assert
        await listening.Awaiting(task => task).Should().ThrowAsync<OperationCanceledException>();

        async Task ReloadAsync(CancellationToken cancellationToken)
        {
            if (++calls > 1)
                heard.TrySetResult();
            else
                await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");
        }
    }

    [Fact]
    public async Task Given_A_Quiet_Connection_The_Listener_Checks_It_And_Reloads_Again()
    {
        // Arrange
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var storage = Host.Services.GetRequiredService<SettingsStorage>();
        var again = new TaskCompletionSource();
        var calls = 0;

        // Act
        var listening = storage.ListenAsync(ReloadAsync, TimeSpan.FromMilliseconds(10), stopping.Token);
        await again.Task.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        await stopping.CancelAsync();

        // Assert
        await listening.Awaiting(task => task).Should().ThrowAsync<OperationCanceledException>();

        Task ReloadAsync(CancellationToken cancellationToken)
        {
            if (++calls > 2) again.TrySetResult();

            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Given_A_Broken_Listening_Connection_The_Instance_Listens_Again()
    {
        // Arrange
        var clock = new ReconnectClock();
        var application = $"listener-{AggregateId:N}";
        await using var instance = await StartInstanceAsync(clock, application);
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");
        await instance.WaitForOptionsAsync<SampleOptions>(options => options.Delay == $"{Settings.Delay.Default}", Ct);

        // Act
        var hasWaited = clock.Waiting.IsCompleted;
        var killed = await TerminateListenerAsync(application);
        await clock.Waiting.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        clock.Advance(SettingsWatcher.ReconnectDelay);
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Updated}");

        // Assert
        hasWaited.Should().BeFalse("the clock tells of the listener alone");
        killed.Should().Be(1);
        await instance.WaitForOptionsAsync<SampleOptions>(options => options.Delay == $"{Settings.Delay.Updated}", Ct);
    }

    [Fact]
    public async Task Given_A_Lost_Notification_The_Poll_Finds_The_Change()
    {
        // Arrange
        await GivenStored(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Act
        Fixture.Clock.Advance(SettingsWatcher.PollInterval);

        // Assert
        await Other.WaitForOptionsAsync<SampleOptions>(options => options.Delay == $"{Settings.Delay.Default}", Ct);
    }

    [Fact]
    public async Task Given_Reloads_And_Changes_At_Once_The_Last_Change_Stays_In_Force()
    {
        // Arrange
        var other = Other.Services.GetRequiredService<StoredSettings>();

        // Act
        var reloads = Enumerable
            .Range(0, 20)
            .Select(_ => other.ReloadAsync(Ct))
            .ToList();

        await ChangeAsync(SampleOptions.DelayPath, "1");
        await ChangeAsync(SampleOptions.DelayPath, "2");
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");
        await Task.WhenAll([.. reloads, other.ReloadAsync(Ct)]);

        // Assert
        Other.Options<SampleOptions>().Delay.Should().Be($"{Settings.Delay.Default}");
    }

    [Fact]
    public async Task Given_No_Database_The_App_Does_Not_Start_And_Its_Error_Holds_No_Password()
    {
        // Arrange
        const string connectionString =
            "Host=127.0.0.1;Port=1;Database=crawlstone;Username=crawlstone;Password=fake-password";

        // Act
        var start = () => _fixture.StartInstanceAsync(builder =>
            builder.UseSetting("Database:ConnectionString", connectionString));

        // Assert
        await start.Should()
            .ThrowAsync<NpgsqlException>()
            .Where(exception => !exception.ToString().Contains("fake-password"));
    }

    private Task<IAlbaHost> StartInstanceAsync(TimeProvider clock, string application)
    {
        var connectionString = Host.Services
            .GetRequiredService<IConfiguration>()
            .GetValue<string>(PersistenceConfiguration.ConnectionStringKey);

        return _fixture.StartInstanceAsync(builder =>
        {
            builder.UseSetting(
                PersistenceConfiguration.ConnectionStringKey,
                $"{connectionString};Application Name={application}");
            builder.ConfigureServices(services => services.AddSingleton(clock));
        });
    }

    // Waits until the backend is gone, as an administrator or a restart of Postgres would end it
    private async Task<long> TerminateListenerAsync(string application)
    {
        await using var command = Host.Services
            .GetRequiredService<NpgsqlDataSource>()
            .CreateCommand(
                "select count(pg_terminate_backend(pid, 5000)) from pg_stat_activity "
                + "where application_name = $1 and query = 'listen crawlstone_settings'");

        command.Parameters.Add(new() { Value = application });

        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }
}
