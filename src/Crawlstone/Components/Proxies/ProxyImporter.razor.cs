using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Importing;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Proxies;

public partial class ProxyImporter
{
    // The longest list in UTF-8, at four bytes a letter
    private const long MostBytes = 4L * ProxyList.MaxLength;

    private void Reset()
    {
        _opened++;
        _previewing.Dispose();
        _previewing = new CancellationTokenSource();
        _parsed = null;
        _import = null;
        _busy = false;
        _failure = null;
        _country = null;
        _scheme = ProxyScheme.Http;
    }

    private async Task LoadPreviewAsync(CancellationToken token)
    {
        var text = await ReadListAsync(token);
        var country = string.IsNullOrWhiteSpace(_country) ? null : _country;

        // Thousands of lines, away from the circuit's thread
        var list = await Task.Run(() => ProxyList.Parse(text, _scheme, country), token);
        token.ThrowIfCancellationRequested();
        if (list.Lines.Count == 0 && list.Problems.Count == 0)
        {
            _failure = "Paste at least one line.";
            return;
        }

        var import = await Proxies.PreviewAsync(list, token);
        token.ThrowIfCancellationRequested();
        _import = import;
        _parsed = list;
        _isPreviewNew = true;
    }

    private async Task<string> ReadListAsync(CancellationToken token)
    {
        _reader ??= new ProxyListReader(JS);
        if (await _reader.ReadAsync(_list) is not { } stream)
            throw new InvalidOperationException("The browser gave no list.");

        await using (stream)
        {
            if (stream.Length > MostBytes) ProxyList.Parse(new string(' ', ProxyList.MaxLength + 1));

            await using var bytes = await stream.OpenReadStreamAsync(MostBytes, token);
            using var text = new StreamReader(bytes);

            return await text.ReadToEndAsync(token);
        }
    }

    private async Task RunAsync(string failure, CancellationToken token, Func<CancellationToken, Task> run)
    {
        var sheet = _opened;
        _busy = true;
        _failure = null;

        try
        {
            await run(token);
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            // Nobody waits for a preview once its sheet is closed, or for anything once the page is left
        }
        catch (CrawlstoneException exception)
        {
            Tell(sheet, failure, exception.Message);
        }
        catch (Exception exception)
        {
            // Without what was pasted, which holds passwords
            Logger.LogWarning("The list of proxies can't be handled: {Error}", exception.GetType().Name);
            Tell(sheet, failure, "Try again in a moment.");
        }
        finally
        {
            if (sheet == _opened) _busy = false;
        }
    }

    // In the sheet it was sent from, or in a toast once that is gone
    private void Tell(int sheet, string failure, string reason)
    {
        if (IsStill(sheet)) _failure = $"{failure}. {reason}";
        else Toasts.Show(failure, reason, Tone.Warning);
    }

    private bool IsStill(int sheet) => Open && sheet == _opened;

    // Reads a pasted list as a stream: as an event's value it would be too big for one message of the circuit
    private sealed class ProxyListReader(IJSRuntime js)
        : JsModule(js, "./Components/Proxies/ProxyImporter.razor.js")
    {
        public async Task<IJSStreamReference?> ReadAsync(ElementReference textarea)
        {
            var (_, stream) = await InvokeAsync<IJSStreamReference>("read", textarea);
            return stream;
        }
    }
}
