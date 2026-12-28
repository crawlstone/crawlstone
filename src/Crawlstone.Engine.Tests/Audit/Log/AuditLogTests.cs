using Crawlstone.Engine.Audit;
using Crawlstone.Engine.Audit.Entries;
using Crawlstone.Engine.Audit.Log;
using Crawlstone.Engine.Settings.Events;
using Crawlstone.Engine.Settings.Storage;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using Crawlstone.Engine.Tests.Settings.Support;
using JasperFx.Events.Projections;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Audit.Log;

public class AuditLogTests(SettingsFixture fixture) : SettingsTestBase(fixture)
{
    // Events no administrator causes, each with the reason beside it
    private static readonly Type[] NotAudited = [];

    private AuditLog Log => Host.Services.GetRequiredService<AuditLog>();

    // The administrator's name is the test's own, so nobody else's entries are listed
    private AuditFilter Mine => new()
    {
        Actor = Administrator.Name
    };

    [Fact]
    public async Task Given_A_Changed_Setting_The_Entry_Says_Who_Changed_What_From_What_To_What()
    {
        // Arrange
        var change = new AuditChange("Delay", "250", $"{Settings.Delay.Default}");

        // Act
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");
        var entries = await Log.ListAsync(Mine, after: null, count: 10, Ct);

        // Assert
        entries.Should().ContainSingle();
        entries[0].Area.Should().Be("Settings");
        entries[0].Action.Should().Be("changed Sample › Delay");
        entries[0].Changes.Should().Equal(change);
    }

    [Theory]
    [InlineData(nameof(SampleOptions.Count), "7", "Count", "5 samples", "7 samples")]
    [InlineData(nameof(SampleOptions.Mode), "OnDemand", "Mode", "Every time", "When asked")]
    public async Task Given_A_Unit_Or_A_Choice_The_Entry_Has_The_Words_Of_The_Form(
        string name, string entered, string label, string before, string after)
    {
        // Act
        await ChangeAsync($"{SampleOptions.Section}:{name}", entered);
        var entries = await Log.ListAsync(Mine, after: null, count: 10, Ct);

        // Assert
        entries.Should().ContainSingle();
        entries[0].Changes.Should().Equal(new AuditChange(label, before, after));
    }

    [Fact]
    public async Task Given_A_Changed_Secret_The_Entry_Says_Only_That_It_Changed()
    {
        // Arrange
        var change = new AuditChange("API key", null, null, IsSecret: true);

        // Act
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);
        var entries = await Log.ListAsync(Mine, after: null, count: 10, Ct);

        // Assert
        entries.Should().ContainSingle();
        entries[0].Action.Should().Be("changed Sample › API key");
        entries[0].Changes.Should().Equal(change);
    }

    [Fact]
    public async Task Given_A_Reset_Setting_The_Entry_Holds_The_Value_That_Applies_Again()
    {
        // Arrange
        var change = new AuditChange("Delay", $"{Settings.Delay.Default}", "250");
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Act
        await ResetAsync(SampleOptions.DelayPath);
        var entries = await Log.ListAsync(Mine, after: null, count: 1, Ct);

        // Assert
        entries[0].Action.Should().Be("reset Sample › Delay");
        entries[0].Changes.Should().Equal(change);
    }

    [Fact]
    public async Task Given_A_Refused_Change_There_Is_No_Entry()
    {
        // Act
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Invalid}");
        var entries = await Log.ListAsync(Mine, after: null, count: 10, Ct);

        // Assert
        entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Setting_No_Longer_There_The_Entry_Names_Its_Path()
    {
        // Arrange
        await using var session = NewSession();
        session.LastModifiedBy = Administrator.Name;
        session.Events.Append(SettingOverrides.StreamId, new SettingChanged("Gone:Removed", "1", "2", false));

        // Act
        await session.SaveChangesAsync(Ct);
        var entries = await Log.ListAsync(Mine, after: null, count: 10, Ct);

        // Assert
        entries.Should().ContainSingle();
        entries[0].Action.Should().Be("changed Gone:Removed");
    }

    [Fact]
    public async Task Given_Pages_Every_Entry_Is_On_One_Of_Them_The_Newest_First()
    {
        // Arrange
        string[] values = ["1", "2", "3", "4", "5"];
        foreach (var value in values)
        {
            await ChangeAsync(SampleOptions.DelayPath, value);
        }

        // Act
        var first = await Log.ListAsync(Mine, after: null, count: 2, Ct);
        var second = await Log.ListAsync(Mine, after: first[^1], count: 2, Ct);
        var third = await Log.ListAsync(Mine, after: second[^1], count: 2, Ct);

        // Assert
        AuditEntry[] entries = [.. first, .. second, .. third];
        entries
            .Select(entry => entry.Changes[0].New)
            .Should().Equal("5", "4", "3", "2", "1");
    }

    [Fact]
    public async Task Given_Entries_Of_The_Same_Moment_Every_One_Is_On_One_Page()
    {
        // Arrange
        await using var session = NewSession();
        session.LastModifiedBy = Administrator.Name;
        session.Events.Append(
            SettingOverrides.StreamId,
            new SettingChanged(SampleOptions.DelayPath, null, "1", false),
            new SettingChanged(SampleOptions.DelayPath, "1", "2", false),
            new SettingChanged(SampleOptions.DelayPath, "2", "3", false));
        await session.SaveChangesAsync(Ct);

        // Act
        var first = await Log.ListAsync(Mine, after: null, count: 2, Ct);
        var second = await Log.ListAsync(Mine, after: first[^1], count: 2, Ct);

        // Assert
        AuditEntry[] entries = [.. first, .. second];
        entries
            .Select(entry => entry.Changes[0].New)
            .Should().BeEquivalentTo("1", "2", "3");
    }

    [Fact]
    public async Task Given_A_Time_Range_Its_End_Is_Left_Out()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, "1");
        await ChangeAsync(SampleOptions.DelayPath, "2");
        var all = await Log.ListAsync(Mine, after: null, count: 10, Ct);
        var filter = Mine with
        {
            From = all[1].At,
            Until = all[0].At
        };

        // Act
        var entries = await Log.ListAsync(filter, after: null, count: 10, Ct);

        // Assert
        entries.Select(entry => entry.Id).Should().Equal(all[1].Id);
    }

    [Fact]
    public async Task Given_A_Time_With_Another_Offset_It_Means_The_Same_Moment()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, "1");
        await ChangeAsync(SampleOptions.DelayPath, "2");
        var all = await Log.ListAsync(Mine, after: null, count: 10, Ct);
        var filter = Mine with
        {
            From = all[1].At.ToOffset(TimeSpan.FromHours(2)),
            Until = all[0].At.ToOffset(TimeSpan.FromHours(-7))
        };

        // Act
        var entries = await Log.ListAsync(filter, after: null, count: 10, Ct);

        // Assert
        entries.Select(entry => entry.Id).Should().Equal(all[1].Id);
    }

    [Fact]
    public async Task Given_A_Huge_Count_One_Page_Comes_Back()
    {
        // Arrange
        await using var session = NewSession();
        session.LastModifiedBy = Administrator.Name;
        var changes = Enumerable
            .Range(0, AuditLog.MostEntries + 1)
            .Select(number => (object)new SettingChanged(SampleOptions.DelayPath, null, $"{number}", false));
        session.Events.Append(SettingOverrides.StreamId, [.. changes]);
        await session.SaveChangesAsync(Ct);

        // Act
        var entries = await Log.ListAsync(Mine, after: null, count: int.MaxValue, Ct);

        // Assert
        entries.Should().HaveCount(AuditLog.MostEntries);
    }

    [Fact]
    public async Task The_Actors_Are_Listed_Once_Each()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, "1");
        await ChangeAsync(SampleOptions.DelayPath, "2");

        // Act
        var actors = await Log.ListActorsAsync(Ct);

        // Assert
        actors.Should().ContainSingle(actor => actor == Administrator.Name);
    }

    [Fact]
    public async Task Given_A_Change_Nobody_Is_Named_For_Crawlstone_Is_Listed_And_Finds_It()
    {
        // Arrange
        var path = $"Gone:{AggregateId:N}";
        await using var session = NewSession();
        session.Events.Append(SettingOverrides.StreamId, new SettingChanged(path, "1", "2", false));
        await session.SaveChangesAsync(Ct);

        var filter = new AuditFilter
        {
            Actor = "Crawlstone"
        };

        // Act
        var actors = await Log.ListActorsAsync(Ct);
        var entries = await Log.ListAsync(filter, after: null, count: AuditLog.MostEntries, Ct);

        // Assert
        actors.Should().ContainSingle(actor => actor == "Crawlstone");
        entries.Should().ContainSingle(entry => entry.Action == $"changed {path}");
    }

    [Fact]
    public async Task Given_Another_Area_The_Settings_Are_Left_Out()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, "1");
        var filter = Mine with
        {
            Area = "API keys"
        };

        // Act
        var entries = await Log.ListAsync(filter, after: null, count: 10, Ct);

        // Assert
        entries.Should().BeEmpty();
    }

    [Fact]
    public void Every_Event_Of_The_App_Is_Audited_Or_Listed_As_Not()
    {
        // Arrange
        var audited = Host.Services
            .GetServices<IAuditSource>()
            .SelectMany(source => source.Events);

        // Act
        var projected = Host.Services
            .GetRequiredService<StoreOptions>()
            .Projections.All
            .OfType<ProjectionBase>()
            .SelectMany(projection => projection.IncludedEventTypes)
            .Where(type => type.Assembly == typeof(AuditLog).Assembly)
            .ToList();

        // Assert
        projected.Should().Contain(typeof(SettingReset));
        projected.Except([.. audited, .. NotAudited]).Should().BeEmpty();
    }
}
