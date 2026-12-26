using Crawlstone.Engine.Settings.Events;
using JasperFx.Events;
using Marten.Events.Aggregation;

namespace Crawlstone.Engine.Settings.Storage;

public sealed class SettingOverridesProjection : SingleStreamProjection<SettingOverrides, Guid>
{
    public SettingOverridesProjection()
    {
        IncludeType<SettingChanged>();
        IncludeType<SettingReset>();
    }

    public override SettingOverrides? Evolve(SettingOverrides? snapshot, Guid id, IEvent e)
    {
        var stored = snapshot ?? SettingOverrides.None;

        return e.Data switch
        {
            SettingChanged changed => stored.With(changed.Path, Entry(changed.NewValue, changed.IsSecret)),
            SettingReset reset => stored.With(reset.Path, Entry(null, reset.IsSecret)),
            _ => snapshot
        };

        // Counted here, since Marten's quick append doesn't know an event's version yet when it projects inline
        StoredSetting Entry(string? value, bool isSecret) =>
            new(
                Value: value,
                IsSecret: isSecret,
                Version: stored.Revision + 1,
                ChangedAt: e.Timestamp,
                ChangedBy: e.UserName);
    }
}
