using Crawlstone.Ui.Primitives;
using Microsoft.JSInterop;

namespace Crawlstone.Dashboard.Browser;

// shortcuts.js and the key listener it starts, which release stops, also one that was still starting
internal sealed class CommandKeysModule(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./_content/Crawlstone.UiDashboard/js/shortcuts.js";

    private Task<(bool Ran, IJSObjectReference? Value)>? _listening;

    public Task StartAsync<TCenter>(DotNetObjectReference<TCenter> center, IReadOnlyList<string> letters)
        where TCenter : class
    {
        _listening = InvokeAsync<IJSObjectReference>("start", center, letters);
        return _listening;
    }

    protected override async ValueTask ReleaseAsync(IJSObjectReference module)
    {
        if (_listening is null) return;

        var (_, listener) = await _listening;
        if (listener is null) return;

        await using var held = listener;
        await CallOnReleaseAsync(held, "stop");
    }
}
