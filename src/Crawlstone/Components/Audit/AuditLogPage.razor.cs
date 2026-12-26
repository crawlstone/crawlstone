using System.Globalization;
using Crawlstone.Engine.Features.Audit;

namespace Crawlstone.Components.Audit;

public partial class AuditLogPage
{
    private async Task StartOverAsync()
    {
        await _loading.CancelAsync();
        _loading.Dispose();
        _loading = new CancellationTokenSource();

        _filter = new AuditFilter
        {
            Actor = NullIfEmpty(Actor),
            Area = ChosenArea,
            From = StartOf(RangeValue)
        };
        _entries = null;
        _failed = false;
        _hasOlder = false;
        _loadingOlder = false;
    }

    private DateTimeOffset? StartOf(string range) =>
        range switch
        {
            "24h" => Time.GetUtcNow() - TimeSpan.FromHours(24),
            "7d" => Time.GetUtcNow() - TimeSpan.FromDays(7),
            "30d" => Time.GetUtcNow() - TimeSpan.FromDays(30),
            _ => null
        };

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrEmpty(value)
            ? null
            : value;

    private async Task LoadEntriesAsync(CancellationToken token)
    {
        try
        {
            var page = await Log.ListAsync(_filter!, null, PageSize, token);
            if (token.IsCancellationRequested) return;

            _entries = [.. page];
            _hasOlder = page.Count == PageSize;
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            // Another filter took over
        }
        catch (Exception)
        {
            _failed = true;
        }

        StateHasChanged();
    }

    // Without the names the filter still offers everyone and the one it has
    private async Task LoadActorsAsync(CancellationToken token)
    {
        try
        {
            var actors = await Log.ListActorsAsync(token);
            if (token.IsCancellationRequested) return;

            _actors = actors;
            StateHasChanged();
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            Logger.LogWarning("The names in the audit log couldn't be read: {Error}", exception.GetType().Name);
        }
        catch (Exception)
        {
            // Another filter took over
        }
    }

    // How an entry reads to a person
    private static class AuditWords
    {
        // What Crawlstone did by itself has nobody's name
        public static string ActorOf(AuditEntry entry) => entry.Actor ?? AuditEntry.Crawlstone;

        // Something new had no value before, so there is no before to show
        public static bool IsNew(AuditEntry entry) =>
            entry.Changes.All(change => change.IsSecret || change.Old is null);

        // Settings hold the raw words of a switch and of the search providers, proxies the name of their scheme
        public static string ValueOf(string area, string label, string? value) =>
            value switch
            {
                null or "" => "empty",
                "true" when area == "Settings" => "On",
                "false" when area == "Settings" => "Off",
                _ when area == "Settings" => NameProviders(value),
                "Http" or "Https" or "Socks5" when (area, label) == ("Proxies", "Scheme") => value.ToUpperInvariant(),
                _ => value
            };

        public static string DayOf(DateOnly day, DateOnly today) =>
            (today.DayNumber - day.DayNumber) switch
            {
                0 => "Today",
                1 => "Yesterday",
                _ => day.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture)
            };

        // Entries older than the provider's label hold its enum name, one line of a list each
        private static string NameProviders(string value)
        {
            var lines = value
                .Split('\n')
                .Select(line => line == "SearXng" ? "SearXNG" : line);

            return string.Join('\n', lines);
        }
    }
}
