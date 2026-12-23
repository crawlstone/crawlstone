using Crawlstone.Components.Ui.Primitives;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Ui.DataDisplay;

// The isolated clipboard.js module, imported on first use and released with the component that owns it
internal sealed class ClipboardModule(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./js/clipboard.js";

    // True once the text is on the clipboard; false when the browser refused it or the module did not run
    public async Task<bool> WriteTextAsync(string text)
    {
        var (_, written) = await InvokeAsync<bool>("writeText", text);
        return written;
    }
}
