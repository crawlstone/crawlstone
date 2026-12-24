using System.Globalization;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Searching.Pipeline;
using Crawlstone.Engine.Features.Searching.Providers;
using Crawlstone.Engine.Features.Settings;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>One small search with one provider, also while it rests. An answer ends its rest.</summary>
internal sealed partial class ProviderTrial(
    ISearchProvider provider, string settingPath, ProviderCooldowns cooldowns, NetworkClock clock,
    ILogger<ProviderTrial> logger)
    : ISettingsTest
{
    // As long as a search waits for one call
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private static readonly ProviderQuery Query = new(
        Text: "wikipedia",
        Source: SearchSource.Web,
        Count: 1,
        Page: 1,
        TimeRange: null,
        Country: null,
        Language: null,
        Location: null,
        SafeSearch: false);

    public string SettingPath => settingPath;

    public string Name => ProviderNames.Of(provider.Kind);

    public bool IsReady => provider.IsConfigured;

    public async Task<SettingsTestResult> RunAsync(CancellationToken cancellationToken)
    {
        if (!IsReady) return Failed("is not set up");

        using var deadline = new Deadline(Limit, clock, cancellationToken);
        var start = clock.Now;
        var rest = cooldowns.RestOf(provider.Kind);

        try
        {
            var result = await provider.SearchAsync(Query, deadline.Token);

            if (result.Hits.Count == 0 && result.HasFailedEngines)
                return Failed("found nothing, since engines it asked did not answer");

            cooldowns.End(provider.Kind, rest);

            return Answered(clock.Since(start));
        }
        catch (SearchProviderException failure)
        {
            return Failed(failure.Message);
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
            return Failed("did not answer in time");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnexpected(provider.Kind, exception.GetType().Name);
            return Failed("could not be tried. The log of the server tells more");
        }
    }

    private SettingsTestResult Answered(TimeSpan duration)
    {
        var seconds = duration.TotalSeconds.ToString("0.0", CultureInfo.CurrentCulture);

        return new SettingsTestResult(true, $"{Name} answered in {seconds} s.");
    }

    private SettingsTestResult Failed(string why) => new(false, $"{Name} {why}.");

    // The type alone: a message can hold an address or a key
    [LoggerMessage(Level = LogLevel.Warning, Message = "The test of {Provider} failed with {Exception}")]
    private partial void LogUnexpected(SearchProviderKind provider, string exception);
}
