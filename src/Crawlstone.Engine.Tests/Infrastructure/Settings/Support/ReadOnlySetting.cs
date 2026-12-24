using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

// A mistake a feature could make; it has no [RuntimeSettings], or every host of the tests would fail on it
public sealed class ReadOnlySetting
{
    [Setting("Fixed", "Cannot be written.")]
    public int Fixed { get; } = 1;
}
