using System.Globalization;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Proxies.Formats;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Proxies;

public partial class ProxiesPage
{
    // By the numbers in them, so proxy 9 stands before proxy 10
    private static readonly StringComparer ByName =
        StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.NumericOrdering);

    private void ApplyFilters()
    {
        var search = Search?.Trim();
        var status = Filtered;

        _shown =
        [
            .. (_states ?? [])
                .OrderBy(state => state.Proxy.Name, ByName)
                .Where(state => status is null || ProxyWords.StatusOf(state) == status)
                .Where(state => string.IsNullOrEmpty(search) || Matches(state.Proxy, search))
        ];
    }

    private static bool Matches(ProxyEndpoint proxy, string search) =>
        proxy.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || proxy.Address.Contains(search, StringComparison.OrdinalIgnoreCase)
        || string.Equals(proxy.Country, search, StringComparison.OrdinalIgnoreCase);

    private IReadOnlyList<DropdownMenuEntry> ActionsOf(ProxyState state) =>
    [
        new DropdownMenuItem("Edit", IconName.Pencil, OnSelect: Callback(() => OpenEdit(state))),
        new DropdownMenuItem(
            "Test", IconName.Activity, Disabled: _testing.Contains(state.Proxy.Id),
            OnSelect: Callback(() => TestAsync(state))),
        state.Proxy.Enabled
            ? new DropdownMenuItem("Disable", IconName.Pause, OnSelect: Callback(() => SwitchAsync(state)))
            : new DropdownMenuItem("Enable", IconName.Play, OnSelect: Callback(() => SwitchAsync(state))),
        new DropdownMenuItem(
            "Remove", IconName.Trash, Destructive: true, OnSelect: Callback(() => _removing = state))
    ];

    private EventCallback Callback(Action action) => EventCallback.Factory.Create(this, action);

    private EventCallback Callback(Func<Task> action) => EventCallback.Factory.Create(this, action);

    private void TellTested(ProxyState state, ProxyTest test)
    {
        var tone = test.Outcome is ProxyTestOutcome.Passed ? Tone.Success : Tone.Warning;
        var title = test.Outcome switch
        {
            ProxyTestOutcome.Passed => "The proxy passed its test",
            ProxyTestOutcome.Unknown => "The test couldn't tell",
            _ => "The proxy failed its test"
        };

        Toasts.Show(title, $"{state.Proxy.Name}: {test.Message}", tone);
    }

    private async Task ChangeAsync(string failure, Func<Caller, Task> change)
    {
        try
        {
            var authentication = await Authentication;
            await change(authentication.User.Caller);
        }
        catch (CrawlstoneException exception)
        {
            Toasts.Show(failure, exception.Message, Tone.Warning);
        }
        catch (Exception exception)
        {
            // Also to whoever has left, which ends a change under way
            Tell(failure, exception);
        }

        await ReloadAsync();
    }

    private void Tell(string failure, Exception exception)
    {
        Note(failure, exception);
        Toasts.Show(failure, "Try again in a moment.", Tone.Warning);
    }

    // The type alone: a message could quote an address or a login
    private void Note(string failure, Exception exception) =>
        Logger.LogWarning("{Failure}: {Error}", failure, exception.GetType().Name);
}
