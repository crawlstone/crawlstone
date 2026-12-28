using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Changes;
using Crawlstone.Engine.Settings.Events;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Engine.Settings.Storage;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using JasperFx.Events;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Settings.Support;

[Collection(nameof(SettingsTestCollection))]
public abstract class SettingsTestBase(SettingsFixture fixture) : TestBase(fixture), IAsyncLifetime
{
    protected SettingsTestData Settings => Data.Of<SettingsTestData>();

    protected Caller Administrator => new(CallerKind.User, null, Settings.Administrator);

    protected Caller OtherAdministrator => new(CallerKind.User, null, Settings.Administrator.Updated);

    protected IAlbaHost Other => fixture.Other;

    protected ISettingsEditor Editor => Host.Services.GetRequiredService<ISettingsEditor>();

    // What an earlier test stored, refused values included
    public virtual async ValueTask InitializeAsync()
    {
        var storage = Host.Services.GetRequiredService<SettingsStorage>();
        var stored = await storage.LoadAsync(Ct);

        foreach (var (path, setting) in stored.Settings.Where(entry => entry.Value.Value is not null))
        {
            await using var session = await storage.OpenChangeAsync(nameof(SettingsTestBase), Ct);
            await storage.SaveAsync(session, [new SettingReset(path, null, null, setting.IsSecret)], Ct);
        }

        await Host.Services.GetRequiredService<StoredSettings>().ReloadAsync(Ct);
        await Other.Services.GetRequiredService<StoredSettings>().ReloadAsync(Ct);
    }

    protected Task<SectionState> StateAsync() => StateOnAsync(Host);

    protected static Task<SectionState> StateOnAsync(IAlbaHost host) =>
        host.Services
            .GetRequiredService<ISettingsEditor>()
            .ReadAsync(SampleOptions.Editable, Ct);

    protected Task<SaveResult> ChangeAsync(string path, string value) =>
        SaveAsync(new Dictionary<string, string?>
        {
            [NameOf(path)] = value
        });

    protected Task<SaveResult> ResetAsync(string path) =>
        SaveAsync(new Dictionary<string, string?>
        {
            [NameOf(path)] = null
        });

    protected async Task<SaveResult> SaveAsync(Dictionary<string, string?> values)
    {
        MomentPasses();
        var state = await StateAsync();

        return await Editor.SaveAsync(SampleOptions.Editable, values, state.Revision, Administrator, Ct);
    }

    private static string NameOf(string path) => path[(SampleOptions.Section.Length + 1)..];

    protected Task<IAlbaHost> StartInstanceAsync(FullLog? recorder = null) =>
        fixture.StartInstanceAsync(builder =>
        {
            if (recorder is not null) builder.ConfigureServices(recorder.Register);
        });

    protected async Task<IEvent> LastEventAsync()
    {
        var stream = await FetchStreamAsync(SettingOverrides.StreamId);
        return stream[^1];
    }

    // As an older release or another program would have stored it: no check and no notification
    protected async Task GivenStored(string path, string value, bool isSecret = false) =>
        await Given(
            SettingOverrides.StreamId,
            new SettingChanged(path, null, value, isSecret)
        );

    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
