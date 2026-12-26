using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Proxies.Forms;
using Crawlstone.Ui.Primitives;

namespace Crawlstone.Components.Proxies;

public partial class ProxyEditor
{
    // In the order of the form
    private IReadOnlyList<(string Field, Func<ValueTask> Focus)> Fields =>
    [
        ("host", _hostInput.FocusAsync),
        ("port", _portInput.FocusAsync),
        ("user", _userInput.FocusAsync),
        ("password", _passwordInput.FocusAsync),
        ("country", _countryInput.FocusAsync),
        ("label", _labelInput.FocusAsync),
        ("note", _noteInput.FocusAsync)
    ];

    private void Fill(ProxyEndpoint? proxy)
    {
        _fields = ProxyFields.Of(proxy);
        _problems = new Dictionary<string, string[]>();
        _failure = null;
        _base = proxy;
        _listed = proxy;
        _news = null;
        _before = null;
        _isShown = false;
        _foundRemoved = false;
        _saving = false;
        _saved = false;
        _opened++;
    }

    private async Task FocusFirstProblemAsync()
    {
        var wrong = Fields.FirstOrDefault(field => _problems.ContainsKey(field.Field));
        if (wrong.Focus is { } focus) await focus();
    }

    private async Task TrySaveAsync(int sheet, ProxyEndpoint? seen)
    {
        try
        {
            var authentication = await Authentication;
            var by = authentication.User.Caller;

            var changed = await SendAsync(seen, by);
            if (changed is null) await FinishAsync(sheet);
            else await StopForChangeAsync(sheet, seen, changed);
        }
        catch (CrawlstoneException exception)
            when (IsStill(sheet) && exception.Error.Details is IReadOnlyDictionary<string, string[]> details)
        {
            _problems = details;
            _focusProblem = true;
        }
        catch (CrawlstoneException exception) when (exception.Error.Code is ErrorCode.NotFound)
        {
            await StopForRemovalAsync(sheet, seen, exception.Message);
        }
        catch (CrawlstoneException exception)
        {
            Tell(sheet, seen, exception.Message);
        }
        catch (Exception exception)
        {
            // The type alone: a message could quote what was entered, a password included
            Logger.LogWarning("The proxy wasn't saved: {Error}", exception.GetType().Name);
            Tell(sheet, seen, "Try again in a moment.");
        }
        finally
        {
            if (sheet == _opened) _saving = false;
        }
    }

    // None once it is saved, or the proxy as somebody else made it meanwhile
    private async Task<ProxyEndpoint?> SendAsync(ProxyEndpoint? seen, Caller by)
    {
        if (seen is not null) return await Proxies.ChangeAsync(seen, _fields.Entered(), by, _left.Token);

        await Proxies.AddAsync(_fields.Entered(), by, _left.Token);
        return null;
    }

    private async Task FinishAsync(int sheet)
    {
        if (IsStill(sheet))
        {
            _saved = true;
            _fields.Password = null;
            await OnClose.InvokeAsync();
        }

        await OnSaved.InvokeAsync();
    }

    private async Task StopForChangeAsync(int sheet, ProxyEndpoint? seen, ProxyEndpoint changed)
    {
        // The list first: the notice shows once the save has ended, and the focus goes there with it
        if (IsStill(sheet)) Hear(changed);
        await OnSaved.InvokeAsync();
        if (!IsStill(sheet))
        {
            TellNotSaved(seen, "Somebody else changed it meanwhile.");
            return;
        }

        Warn();
    }

    private async Task StopForRemovalAsync(int sheet, ProxyEndpoint? seen, string reason)
    {
        if (IsStill(sheet))
        {
            _foundRemoved = true;
            _focusNotice = true;
        }
        else
        {
            TellNotSaved(seen, reason);
        }

        await OnSaved.InvokeAsync();
    }

    // Taken back before anybody was warned, a change is none
    private void Hear(ProxyEndpoint now) => _news = now.HasFieldsOf(_base!) ? null : now;

    // The fields follow at the press and not with the news, since what was typed may still be on its way then
    private void Warn()
    {
        if (_news is { } news)
        {
            _fields.Follow(_base!, news);
            _before = _base;
            _base = news;
            _news = null;
            _isShown = false;
        }

        _failure = null;
        _focusNotice = true;
    }

    // In the sheet it was sent from, or in a toast once that is gone
    private void Tell(int sheet, ProxyEndpoint? sent, string reason)
    {
        if (!IsStill(sheet))
        {
            TellNotSaved(sent, reason);
            return;
        }

        _failure = $"The proxy wasn't saved. {reason}";
        _focusNotice = true;
    }

    private void TellNotSaved(ProxyEndpoint? sent, string reason)
    {
        var description = sent is null
            ? reason
            : $"{sent.Name}: {reason}";

        Toasts.Show("The proxy wasn't saved", description, Tone.Warning);
    }

    private bool IsStill(int sheet) => Open && sheet == _opened;
}
