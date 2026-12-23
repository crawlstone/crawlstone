using Crawlstone.Components.Ui.Primitives;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Shell.Commands;

// shortcuts.js and the key listener it starts, which release stops, also one that was still starting
internal sealed class CommandKeysModule(IJSRuntime js) : JsModule(js, CommandCenter.ModulePath)
{
    private Task<(bool Ran, IJSObjectReference? Value)>? _listening;

    public Task StartAsync(DotNetObjectReference<CommandCenter> center, IReadOnlyList<string> letters)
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
