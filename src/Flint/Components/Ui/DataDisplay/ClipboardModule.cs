using Microsoft.JSInterop;

namespace Flint.Components.Ui.DataDisplay;

// The isolated clipboard.js module, imported on first use and released with the component that owns it
internal sealed class ClipboardModule(IJSRuntime js) : IAsyncDisposable
{
    public const string ModulePath = "./js/clipboard.js";

    private IJSObjectReference? _module;

    // True once the text is on the clipboard, false when the browser refused to write it
    public async ValueTask<bool> WriteTextAsync(string text)
    {
        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
            return await _module.InvokeAsync<bool>("writeText", text);
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException)
        {
            // A module that failed to load or to run leaves the text off the clipboard, as a refusal does
            return false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null) return;

        try
        {
            await _module.DisposeAsync();
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException)
        {
            // Best effort, the module is gone with the page either way
        }
    }
}
