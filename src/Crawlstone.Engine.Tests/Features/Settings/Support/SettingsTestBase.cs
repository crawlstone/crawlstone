using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using Crawlstone.Engine.Tests.Security.Secrets.Support;
using JasperFx.Events;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Settings.Support;

[Collection(nameof(SettingsTestCollection))]
public abstract class SettingsTestBase(SettingsFixture fixture) : TestBase(fixture), IAsyncLifetime
{
    protected SettingsTestData Settings => Data.Of<SettingsTestData>();

    protected Caller Administrator => new(CallerKind.User, null, Settings.Administrator);

    protected Caller OtherAdministrator => new(CallerKind.User, null, Settings.Administrator.Updated);

    protected IAlbaHost Other => fixture.Other;

    protected RuntimeSettings Runtime => Host.Services.GetRequiredService<RuntimeSettings>();

    protected RuntimeSettings OtherRuntime => Other.Services.GetRequiredService<RuntimeSettings>();

    // What an earlier test stored, refused values included
    public virtual async ValueTask InitializeAsync()
    {
        var storage = Host.Services.GetRequiredService<SettingsStorage>();
        var stored = await storage.LoadAsync(Ct);

        foreach (var (path, setting) in stored.Settings.Where(entry => entry.Value.Value is not null))
        {
            await using var session = await storage.OpenChangeAsync(nameof(SettingsTestBase), Ct);
            await storage.SaveAsync(session, new SettingReset(path, null, null, setting.IsSecret), Ct);
        }

        await Host.Services.GetRequiredService<StoredSettings>().ReloadAsync(Ct);
        await Other.Services.GetRequiredService<StoredSettings>().ReloadAsync(Ct);
    }

    protected Task<SettingResult> ChangeAsync(string path, string value)
    {
        MomentPasses();
        return Runtime.ChangeAsync(path, value, Runtime.Get(path).Version, Administrator, Ct);
    }

    protected Task<SettingResult> ResetAsync(string path)
    {
        MomentPasses();
        return Runtime.ResetAsync(path, Runtime.Get(path).Version, Administrator, Ct);
    }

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
