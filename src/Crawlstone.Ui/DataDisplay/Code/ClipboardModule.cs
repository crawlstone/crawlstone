using Crawlstone.Ui.Primitives;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.DataDisplay.Code;

/// <summary>
/// The isolated clipboard.js module, imported on first use and released with the component that owns it.
/// </summary>
public sealed class ClipboardModule(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./_content/Crawlstone.Ui/js/clipboard.js";

    /// <summary>
    /// Whether the text is on the clipboard; false when the browser refused it or the module did not run.
    /// </summary>
    public async Task<bool> WriteTextAsync(string text)
    {
        var (_, written) = await InvokeAsync<bool>("writeText", text);
        return written;
    }
}
